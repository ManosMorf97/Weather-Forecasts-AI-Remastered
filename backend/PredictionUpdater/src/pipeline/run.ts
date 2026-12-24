import { logger } from '../logging/logger.js';
import { pollForecasts } from './poll.js';
import { storeForecasts } from './store.js';
import { notifyDangerForecasts } from './notify.js';
import { purgeOldForecasts } from './cleanup.js';
import type { CleanupResult, CycleDeps, CycleResult } from './types.js';

// One full UC11 cycle: clean up old forecasts -> read selections -> poll -> store -> notify.
// Intended to be invoked as a run-once job by an external scheduler (cron / k8s CronJob /
// cloud scheduler).
export async function runCycle(deps: CycleDeps): Promise<CycleResult> {
  // Runs first and on its own, so old data is removed even when nobody has a selection.
  const cleanup = await tryPurgeOldForecasts(deps);

  const selections = await deps.selectionsRepo.getServiceSelections();

  if (selections.length === 0) {
    // A3: nobody has a (city, service) selection - nothing to poll.
    logger.info('no user (city, service) selections; cycle is a no-op');
    return { selections: 0, cleanup, allServicesFailed: false };
  }

  const poll = await pollForecasts(selections, deps.registry);

  const retrievedAt = new Date();
  const store = await storeForecasts(deps.forecastsRepo, poll.results, retrievedAt);

  const notify = await notifyDangerForecasts(deps.notificationsRepo, deps.users, deps.email);

  const allServicesFailed = poll.servicesAttempted > 0 && poll.servicesSucceeded === 0;
  if (allServicesFailed) {
    logger.error({ failedServices: poll.failedServices }, 'all services failed this cycle');
  }

  return { selections: selections.length, poll, store, notify, cleanup, allServicesFailed };
}

// Cleanup is housekeeping: if it fails, log it and still poll - fresh forecasts matter more.
async function tryPurgeOldForecasts(deps: CycleDeps): Promise<CleanupResult | undefined> {
  try {
    return await purgeOldForecasts(deps.forecastsRepo, new Date());
  } catch (err) {
    logger.error({ err }, 'failed to delete old forecasts');
    return undefined;
  }
}
