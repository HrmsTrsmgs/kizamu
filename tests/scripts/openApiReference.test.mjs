import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { once } from 'node:events';
import { mkdir, mkdtemp, readFile, rm, writeFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { tmpdir } from 'node:os';
import { basename, dirname, extname, join, resolve, sep } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import { runInNewContext } from 'node:vm';

const repositoryRoot = fileURLToPath(new URL('../../', import.meta.url));

test('公開用ディレクトリから正本のOpenAPI定義とSwaggerUIを静的配信できます', async function 公開用ディレクトリから正本のOpenAPI定義とSwaggerUIを静的配信できます(t) {
  const { outputDirectory, siteUrl } = await ArrangeStaticSite(t);

  const build = buildOpenApiReference(outputDirectory);

  assert.equal(build.status, 0, '公開用ディレクトリの生成コマンドが成功しませんでした。');
  const html = (await readStaticAsset('index.html', siteUrl)).toString('utf8');
  assert.match(html, /<link\b[^>]*href=["'](?:\.\/)?swagger-ui\.css["'][^>]*>/i);
  assert.match(html, /<script\b[^>]*src=["'](?:\.\/)?swagger-ui-bundle\.js["'][^>]*>\s*<\/script>/i);
  assert.match(html, /<script\b[^>]*src=["'](?:\.\/)?swagger-initializer\.js["'][^>]*>\s*<\/script>/i);

  const configuration = readSwaggerConfiguration((await readStaticAsset('swagger-initializer.js', siteUrl)).toString('utf8'));
  assert.equal(configuration.dom_id, '#swagger-ui');
  assert.match(html, /<div\b[^>]*id=["']swagger-ui["'][^>]*>/i);
  assert.deepEqual(Array.from(configuration.supportedSubmitMethods), []);
  assert.equal(new URL(configuration.url, siteUrl).origin, siteUrl.origin);
  assert.deepEqual(
    await readStaticAsset(configuration.url, siteUrl),
    await readFile(join(repositoryRoot, 'contracts/openapi.yaml')),
  );
  assert.deepEqual(
    await readStaticAsset('swagger-ui.css', siteUrl),
    await readFile(join(repositoryRoot, 'node_modules/swagger-ui-dist/swagger-ui.css')),
  );
  assert.deepEqual(
    await readStaticAsset('swagger-ui-bundle.js', siteUrl),
    await readFile(join(repositoryRoot, 'node_modules/swagger-ui-dist/swagger-ui-bundle.js')),
  );
});

test('公開用ディレクトリにSwaggerUIのLICENSEとNOTICEを公式パッケージと同じ内容で含めます', {
  skip: '[static-openapi-001 1] 理由: LICENSEとNOTICEの同梱契約をまだ直接検証していません。解除条件: 進行役がこの例を次のRGR対象に選ぶこと。',
}, async function 公開用ディレクトリにSwaggerUIのLICENSEとNOTICEを公式パッケージと同じ内容で含めます(t) {
  const { outputDirectory, siteUrl } = await ArrangeStaticSite(t);

  const build = buildOpenApiReference(outputDirectory);

  assert.equal(build.status, 0, '公開用ディレクトリの生成コマンドが成功しませんでした。');
  assert.deepEqual(
    await readStaticAsset('LICENSE', siteUrl),
    await readFile(join(repositoryRoot, 'node_modules/swagger-ui-dist/LICENSE')),
  );
  assert.deepEqual(
    await readStaticAsset('NOTICE', siteUrl),
    await readFile(join(repositoryRoot, 'node_modules/swagger-ui-dist/NOTICE')),
  );
});

test('公開用ディレクトリの生成後も生成対象外の既存ファイルの内容を保ちます', {
  skip: '[static-openapi-001 2] 理由: 生成対象外ファイルの保持契約をまだ直接検証していません。解除条件: 進行役がこの例を次のRGR対象に選ぶこと。',
}, async function 公開用ディレクトリの生成後も生成対象外の既存ファイルの内容を保ちます(t) {
  const existingFileName = 'retained.txt';
  const existingContent = '生成前から保存されている内容です。';
  const { outputDirectory, siteUrl } = await ArrangeFor公開用ディレクトリの生成後も生成対象外の既存ファイルの内容を保ちます(t, {
    existingFileName,
    existingContent,
  });

  const build = buildOpenApiReference(outputDirectory);

  assert.equal(build.status, 0, '公開用ディレクトリの生成コマンドが成功しませんでした。');
  assert.equal((await readStaticAsset(existingFileName, siteUrl)).toString('utf8'), existingContent);
});

async function ArrangeFor公開用ディレクトリの生成後も生成対象外の既存ファイルの内容を保ちます(t, { existingFileName, existingContent }) {
  const site = await ArrangeStaticSite(t);
  await mkdir(site.outputDirectory, { recursive: true });
  await writeFile(join(site.outputDirectory, existingFileName), existingContent, 'utf8');
  return site;
}

function buildOpenApiReference(outputDirectory) {
  return spawnSync('pwsh', [
    '-NoProfile', '-File', 'scripts/Build-OpenApiReference.ps1',
    '-OutputDirectory', outputDirectory,
  ], { cwd: repositoryRoot, encoding: 'utf8' });
}

async function ArrangeStaticSite(t) {
  const fixtureRoot = await mkdtemp(join(tmpdir(), 'kizamu-openapi-reference-test-'));
  const outputDirectory = join(fixtureRoot, 'site');
  const contentTypes = {
    '.html': 'text/html; charset=utf-8',
    '.css': 'text/css; charset=utf-8',
    '.js': 'text/javascript; charset=utf-8',
    '.yaml': 'application/yaml; charset=utf-8',
  };
  const server = createServer(async (request, response) => {
    const pathname = decodeURIComponent(new URL(request.url, 'http://localhost').pathname);
    const filePath = resolve(outputDirectory, `.${pathname === '/' ? '/index.html' : pathname}`);
    if (!filePath.startsWith(`${resolve(outputDirectory)}${sep}`)) {
      response.writeHead(404);
      response.end();
      return;
    }
    try {
      const body = await readFile(filePath);
      response.writeHead(200, { 'Content-Type': contentTypes[extname(filePath)] ?? 'application/octet-stream' });
      response.end(body);
    } catch {
      response.writeHead(404);
      response.end();
    }
  });
  t.after(async () => {
    await new Promise((complete, reject) => server.close(error => error ? reject(error) : complete()));
    if (dirname(resolve(fixtureRoot)) !== resolve(tmpdir()) || !basename(fixtureRoot).startsWith('kizamu-openapi-reference-test-')) {
      throw new Error('テスト用一時ディレクトリの範囲を確認できません。');
    }
    await rm(fixtureRoot, { recursive: true, force: true });
  });
  server.listen(0, '127.0.0.1');
  await once(server, 'listening');
  return { outputDirectory, siteUrl: new URL(`http://127.0.0.1:${server.address().port}/`) };
}

async function readStaticAsset(path, siteUrl) {
  const response = await fetch(new URL(path, siteUrl));
  if (!response.ok) {
    throw new Error(`静的配信された資産を取得できません。HTTP ${response.status}`);
  }
  return Buffer.from(await response.arrayBuffer());
}

function readSwaggerConfiguration(initializer) {
  let configuration;
  const SwaggerUIBundle = options => { configuration = options; };
  const context = { SwaggerUIBundle };
  context.window = context;
  runInNewContext(initializer, context);
  context.window.onload?.();
  assert.ok(configuration, 'Swagger UIの初期化が呼び出されませんでした。');
  return configuration;
}
