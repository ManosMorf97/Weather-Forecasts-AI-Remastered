import type { ForecastsRepository } from '../repositories/forecastsRepository.js';
import type { CleanupResult } from './types.js';

// How long a forecast is kept after its Timestamp. WeatherUserActions' AnalyticsService only
// accepts date ranges inside this window - change both together.
export const FORECAST_RETENTION_DAYS = 7;

const DAY_MS = 24 * 60 * 60 * 1000;

// Deletes every forecast whose Timestamp is more than FORECAST_RETENTION_DAYS before `now`.
export async function purgeOldForecasts(
  repo: Pick<ForecastsRepository, 'deleteOlderThan'>,
  now: Date,
): Promise<CleanupResult> {
  const cutoff = new Date(now.getTime() - FORECAST_RETENTION_DAYS * DAY_MS);
  const deleted = await repo.deleteOlderThan(cutoff);
  return { deleted };
}
