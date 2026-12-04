import { test } from '@playwright/test';
import * as fs from 'fs';
import { checkPageA11y } from '../../helpers/axe';
import { ANGULAR_USER_STATE_PATH, TEST_DATA_PATH } from '../../config';

test.use({ storageState: ANGULAR_USER_STATE_PATH });

test.describe('Angular user pages', () => {
  let trainingId: number;
  let attemptId: number;

  test.beforeAll(async () => {
    const data = JSON.parse(fs.readFileSync(TEST_DATA_PATH, 'utf-8'));
    trainingId = data.trainingId;
    attemptId = data.attemptId;
  });

  test('training list', async ({ page }, testInfo) => {
    await page.goto('/trainings');
    await page.waitForLoadState('networkidle');
    await checkPageA11y(page, testInfo);
  });

  test('take training', async ({ page }, testInfo) => {
    // Navigating directly starts an attempt; axe scans the training-taking UI
    await page.goto(`/trainings/${trainingId}/take`);
    await page.waitForLoadState('networkidle');
    await checkPageA11y(page, testInfo);
  });

  test('training result', async ({ page }, testInfo) => {
    await page.goto(`/trainings/attempts/${attemptId}/result`);
    await page.waitForLoadState('networkidle');
    await checkPageA11y(page, testInfo);
  });

  test('history', async ({ page }, testInfo) => {
    await page.goto('/history');
    await page.waitForLoadState('networkidle');
    await checkPageA11y(page, testInfo);
  });
});
