const { test } = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const ts = require('../../src/Car.Ui/node_modules/typescript');
const source = fs.readFileSync(path.join(__dirname, '../../src/Car.Ui/src/app/core/http/api-error.ts'), 'utf8');
const compiled = ts.transpileModule(source, { compilerOptions: { module: ts.ModuleKind.CommonJS } }).outputText;
const output = { exports: {} };
vm.runInNewContext(compiled, { module: output, exports: output.exports });
const { describeApiError } = output.exports;

test('offline, timeout and gateway failures offer connection recovery', () => {
  for (const status of [0, 408, 502, 503, 504]) {
    const error = describeApiError(status, '<html>Upstream stack trace</html>');
    assert.equal(error.title, 'Service unavailable');
    assert.equal(error.recovery, 'connection');
    assert.match(error.message, /not been confirmed/);
    assert.doesNotMatch(error.message, /stack trace/);
  }
});
test('invalid login differs from an expired signed-in session', () => {
  assert.equal(describeApiError(401, null, true).title, 'Unable to sign in');
  assert.equal(describeApiError(401, null, false).title, 'Session expired');
});
test('conflicting changes require explicit reload', () => {
  const error = describeApiError(409, { detail: 'This CAR changed.' });
  assert.equal(error.recovery, 'reload');
  assert.equal(error.message, 'This CAR changed.');
});
test('validation accepts only text messages and displays required-field feedback', () => {
  const error = describeApiError(400, { errors: { Title: ['Title is required.'], Invalid: [null, { debug: 'internal' }] } });
  assert.equal(error.message, 'Title is required.');
});
test('file and rate-limit errors give the user a useful correction', () => {
  assert.match(describeApiError(413, null).message, /20 MB/);
  assert.match(describeApiError(415, null).message, /PDF/);
  assert.match(describeApiError(429, null).message, /Wait a minute/);
});
test('unexpected server failures do not reveal internal details', () => {
  const error = describeApiError(500, { detail: 'DatabasePassword=private' });
  assert.doesNotMatch(error.message, /DatabasePassword/);
  assert.match(error.message, /not been confirmed/);
});
