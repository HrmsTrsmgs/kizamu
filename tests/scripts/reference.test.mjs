import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdtemp, readdir, rm } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { basename, dirname, join, resolve } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';

const repositoryRoot = fileURLToPath(new URL('../../', import.meta.url));

test('静的資料を生成すると指定した公開先の直下にindex.htmlを含めます', async function 静的資料を生成すると指定した公開先の直下にindexを含めます(t) {
  const outputDirectory = await ArrangeOutputDirectory(t);

  const build = BuildReference(outputDirectory);

  assert.equal(build.status, 0, '静的資料の生成コマンドが成功しませんでした。');
  const files = await readdir(outputDirectory, { withFileTypes: true });
  assert.ok(files.some(file => file.name === 'index.html' && file.isFile()), '公開用の入口が生成されていません。');
});

test('静的資料を生成すると公開用の.NET資料にmanifest.jsonを含めません', async function 静的資料を生成すると公開用のNET資料にmanifestを含めません(t) {
  const outputDirectory = await ArrangeOutputDirectory(t);

  const build = BuildReference(outputDirectory);

  assert.equal(build.status, 0, '静的資料の生成コマンドが成功しませんでした。');
  const dotnetFiles = await readdir(join(outputDirectory, 'dotnet'));
  assert.ok(dotnetFiles.includes('index.html'), '.NET資料が生成されていません。');
  assert.deepEqual(dotnetFiles.filter(file => file === 'manifest.json'), []);
});

test('静的資料を生成すると指定した公開先にOpenAPI資料のindex.htmlを含めます', async function 静的資料を生成すると指定した公開先にOpenAPI資料のindexを含めます(t) {
  const outputDirectory = await ArrangeOutputDirectory(t);

  const build = BuildReference(outputDirectory);

  assert.equal(build.status, 0, '静的資料の生成コマンドが成功しませんでした。');
  assert.ok((await readdir(join(outputDirectory, 'openapi'))).includes('index.html'), 'OpenAPI資料が生成されていません。');
});

test('静的資料を生成すると指定した公開先にTypeScript資料のindex.htmlを含めます', async function 静的資料を生成すると指定した公開先にTypeScript資料のindexを含めます(t) {
  const outputDirectory = await ArrangeOutputDirectory(t);

  const build = BuildReference(outputDirectory);

  assert.equal(build.status, 0, '静的資料の生成コマンドが成功しませんでした。');
  assert.ok((await readdir(join(outputDirectory, 'typescript'))).includes('index.html'), 'TypeScript資料が生成されていません。');
});

function BuildReference(outputDirectory) {
  return spawnSync('pwsh', [
    '-NoProfile', '-File', 'scripts/Build-Reference.ps1',
    '-OutputDirectory', outputDirectory,
  ], { cwd: repositoryRoot, stdio: 'ignore' });
}

async function ArrangeOutputDirectory(t) {
  const fixtureRoot = await mkdtemp(join(tmpdir(), 'kizamu-reference-test-'));
  t.after(async () => {
    if (dirname(resolve(fixtureRoot)) !== resolve(tmpdir()) || !basename(fixtureRoot).startsWith('kizamu-reference-test-')) {
      throw new Error('テスト用一時ディレクトリの範囲を確認できません。');
    }
    await rm(fixtureRoot, { recursive: true, force: true });
  });
  return join(fixtureRoot, 'site');
}
