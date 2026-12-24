import { describe, expect, it } from 'vitest';
import { FORECAST_RETENTION_DAYS, purgeOldForecasts } from '../../src/pipeline/cleanup.js';

describe('purgeOldForecasts', () => {
  it('keeps forecasts for 7 days', () => {
    expect(FORECAST_RETENTION_DAYS).toBe(7);
  });

  it('deletes everything older than 7 days before now and reports the count', async () => {
    let receivedCutoff: Date | undefined;
    const repo = {
      deleteOlderThan: async (cutoff: Date) => {
        receivedCutoff = cutoff;
        return 3;
      },
    };

    const result = await purgeOldForecasts(repo, new Date('2026-12-25T12:00:00Z'));

    expect(receivedCutoff).toEqual(new Date('2026-12-18T12:00:00Z'));
    expect(result).toEqual({ deleted: 3 });
  });
});
