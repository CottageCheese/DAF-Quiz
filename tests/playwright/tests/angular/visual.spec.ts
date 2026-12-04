import { test, expect } from '@playwright/test';
import * as fs from 'fs';
import { ANGULAR_USER_STATE_PATH, TEST_DATA_PATH } from '../../config';

/**
 * Visual regression — Angular SPA.
 * Captures full-page screenshots across:
 *   - viewports: 375 (mobile), 768 (tablet), 1440 (desktop)
 *   - themes:    dark, light
 *
 * Baselines live in tests/__snapshots__/visual.spec.ts-snapshots/.
 * Update with: npx playwright test --project=angular visual --update-snapshots
 */

type Viewport = { name: string; width: number; height: number };
type Theme = 'dark' | 'light';

const VIEWPORTS: Viewport[] = [
  { name: '375', width: 375, height: 800 },
  { name: '768', width: 768, height: 1024 },
  { name: '1440', width: 1440, height: 900 },
];

const THEMES: Theme[] = ['dark', 'light'];

async function freezeAnimations(page: import('@playwright/test').Page) {
  await page.addStyleTag({
    content: `
      *, *::before, *::after {
        animation-duration: 0s !important;
        animation-delay: 0s !important;
        transition-duration: 0s !important;
        transition-delay: 0s !important;
        scroll-behavior: auto !important;
      }
      .confetti, #result-confetti { display: none !important; }
      .caret, .cursor { visibility: hidden !important; }
    `,
  });
}

async function setTheme(page: import('@playwright/test').Page, theme: Theme) {
  await page.addInitScript((t) => {
    try { localStorage.setItem('theme', t); } catch { /* ignore */ }
  }, theme);
}

test.describe('Angular visual regression — public', () => {
  for (const vp of VIEWPORTS) {
    for (const theme of THEMES) {
      test(`login @ ${vp.name}w ${theme}`, async ({ page }) => {
        await setTheme(page, theme);
        await page.setViewportSize({ width: vp.width, height: vp.height });
        await page.goto('/login');
        await page.waitForLoadState('networkidle');
        await freezeAnimations(page);
        await expect(page).toHaveScreenshot(`ng-login-${vp.name}-${theme}.png`, {
          fullPage: true,
          maxDiffPixelRatio: 0.01,
        });
      });

      test(`register @ ${vp.name}w ${theme}`, async ({ page }) => {
        await setTheme(page, theme);
        await page.setViewportSize({ width: vp.width, height: vp.height });
        await page.goto('/register');
        await page.waitForLoadState('networkidle');
        await freezeAnimations(page);
        await expect(page).toHaveScreenshot(`ng-register-${vp.name}-${theme}.png`, {
          fullPage: true,
          maxDiffPixelRatio: 0.01,
        });
      });

      test(`leaderboard @ ${vp.name}w ${theme}`, async ({ page }) => {
        await setTheme(page, theme);
        await page.setViewportSize({ width: vp.width, height: vp.height });
        await page.goto('/leaderboard');
        await page.waitForLoadState('networkidle');
        await freezeAnimations(page);
        await expect(page).toHaveScreenshot(`ng-leaderboard-${vp.name}-${theme}.png`, {
          fullPage: false,
          maxDiffPixelRatio: 0.015,
          mask: [page.locator('.lb-grid')],
        });
      });
    }
  }
});

test.describe('Angular visual regression — user authed', () => {
  test.use({ storageState: ANGULAR_USER_STATE_PATH });

  let attemptId: number;
  test.beforeAll(async () => {
    const data = JSON.parse(fs.readFileSync(TEST_DATA_PATH, 'utf-8'));
    attemptId = data.attemptId;
  });

  for (const vp of VIEWPORTS) {
    for (const theme of THEMES) {
      test(`training list @ ${vp.name}w ${theme}`, async ({ page }) => {
        await setTheme(page, theme);
        await page.setViewportSize({ width: vp.width, height: vp.height });
        await page.goto('/trainings');
        await page.waitForLoadState('networkidle');
        await freezeAnimations(page);
        await expect(page).toHaveScreenshot(`ng-training-list-${vp.name}-${theme}.png`, {
          fullPage: false,
          maxDiffPixelRatio: 0.01,
        });
      });

      test(`history @ ${vp.name}w ${theme}`, async ({ page }) => {
        await setTheme(page, theme);
        await page.setViewportSize({ width: vp.width, height: vp.height });
        await page.goto('/history');
        await page.waitForLoadState('networkidle');
        await freezeAnimations(page);
        await expect(page).toHaveScreenshot(`ng-history-${vp.name}-${theme}.png`, {
          fullPage: false,
          maxDiffPixelRatio: 0.01,
          mask: [page.locator('.hist-list'), page.locator('.filter-chip')],
        });
      });

      test(`training result @ ${vp.name}w ${theme}`, async ({ page }) => {
        await setTheme(page, theme);
        await page.setViewportSize({ width: vp.width, height: vp.height });
        await page.goto(`/trainings/attempts/${attemptId}/result`);
        await page.waitForLoadState('networkidle');
        await freezeAnimations(page);
        await page.waitForTimeout(100);
        await expect(page).toHaveScreenshot(`ng-training-result-${vp.name}-${theme}.png`, {
          fullPage: false,
          maxDiffPixelRatio: 0.015,
          mask: [page.locator('.result-hero'), page.locator('.breakdown')],
        });
      });
    }
  }
});
