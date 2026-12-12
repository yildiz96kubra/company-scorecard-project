import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { appVersion } from './appVersion';

describe('appVersion', () => {
  it('R12_app_version_equals_VERSION_file', () => {
    // Vitest frontend/ kökünde çalışır; VERSION depo kökündedir.
    const versionFile = readFileSync(resolve(process.cwd(), '..', 'VERSION'), 'utf8').trim();

    expect(appVersion).toBe(versionFile);
  });
});
