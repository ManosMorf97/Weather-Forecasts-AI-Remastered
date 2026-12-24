import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest';
import type { PrismaClient } from '../../src/generated/prisma/client.js';
import { ForecastsRepository } from '../../src/repositories/forecastsRepository.js';
import { seedUser } from '../support/seed.js';
import { startTestDb, truncateAll, type TestDb } from '../support/testDb.js';

let db: TestDb | undefined;
let prisma: PrismaClient;

beforeAll(async () => {
  db = await startTestDb();
  prisma = db.prisma;
}, 300_000);

afterAll(async () => {
  await db?.stop();
});

afterEach(async () => {
  await truncateAll(prisma);
});

const CUTOFF = new Date('2026-12-18T12:00:00Z');

async function seedCitySite() {
  const service = await prisma.forecastingService.create({
    data: { name: 'Open-Meteo', apiEndpoint: 'https://example.test' },
  });
  const city = await prisma.city.create({
    data: { name: 'Athens', country: 'Greece', latitude: '37.98380000', longitude: '23.72750000' },
  });
  return prisma.citySite.create({ data: { cityId: city.cityId, serviceId: service.serviceId } });
}

function seedForecast(citySiteId: number, timestamp: Date) {
  return prisma.forecast.create({
    data: {
      citySiteId,
      timestamp,
      type: 'CURRENT',
      temperature: '20.0',
      humidity: '50.00',
      windSpeed: '10.00',
      dangerFlag: false,
      offsetMinutes: 120,
      retrievedAt: timestamp,
    },
  });
}

describe('ForecastsRepository.deleteOlderThan', () => {
  it('deletes forecasts before the cutoff and keeps the rest', async () => {
    const citySite = await seedCitySite();
    await seedForecast(citySite.citySiteId, new Date('2026-12-10T12:00:00Z'));
    await seedForecast(citySite.citySiteId, new Date('2026-12-18T11:59:00Z'));
    await seedForecast(citySite.citySiteId, new Date('2026-12-18T12:00:00Z'));
    await seedForecast(citySite.citySiteId, new Date('2026-12-24T12:00:00Z'));

    const deleted = await new ForecastsRepository(prisma).deleteOlderThan(CUTOFF);

    expect(deleted).toBe(2);
    const remaining = await prisma.forecast.findMany({ orderBy: { timestamp: 'asc' } });
    expect(remaining.map((f) => ({ citySiteId: f.citySiteId, timestamp: f.timestamp }))).toEqual([
      { citySiteId: citySite.citySiteId, timestamp: new Date('2026-12-18T12:00:00Z') },
      { citySiteId: citySite.citySiteId, timestamp: new Date('2026-12-24T12:00:00Z') },
    ]);
  });

  it('keeps the ratings of a deleted forecast, unlinked from it', async () => {
    const citySite = await seedCitySite();
    await seedUser(prisma, 'uid-1');
    const oldForecast = await seedForecast(citySite.citySiteId, new Date('2026-12-10T12:00:00Z'));
    const createdAt = new Date('2026-12-10T13:00:00Z');
    await prisma.ratings.create({
      data: {
        UserId: 'uid-1',
        ForecastId: oldForecast.forecastId,
        CitySiteId: citySite.citySiteId,
        Value: 4,
        CreatedAt: createdAt,
        UpdatedAt: createdAt,
      },
    });

    await new ForecastsRepository(prisma).deleteOlderThan(CUTOFF);

    const rating = await prisma.ratings.findFirstOrThrow();
    expect(rating.ForecastId).toBeNull();
    expect(rating.UserId).toBe('uid-1');
    expect(rating.CitySiteId).toBe(citySite.citySiteId);
    expect(rating.Value).toBe(4);
    expect(rating.CreatedAt).toEqual(createdAt);
  });

  it('deletes the notifications of a deleted forecast', async () => {
    const citySite = await seedCitySite();
    await seedUser(prisma, 'uid-1');
    const oldForecast = await seedForecast(citySite.citySiteId, new Date('2026-12-10T12:00:00Z'));
    const recentForecast = await seedForecast(citySite.citySiteId, new Date('2026-12-24T12:00:00Z'));
    const sentAt = new Date('2026-12-10T12:05:00Z');
    for (const forecast of [oldForecast, recentForecast]) {
      await prisma.notification.create({
        data: { userId: 'uid-1', forecastId: forecast.forecastId, channel: 'email', status: 'Sent', sentAt },
      });
    }

    await new ForecastsRepository(prisma).deleteOlderThan(CUTOFF);

    const notification = await prisma.notification.findFirstOrThrow();
    expect(await prisma.notification.count()).toBe(1);
    expect(notification.forecastId).toBe(recentForecast.forecastId);
    expect(notification.userId).toBe('uid-1');
    expect(notification.status).toBe('Sent');
  });
});
