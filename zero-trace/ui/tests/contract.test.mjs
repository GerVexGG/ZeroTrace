import test from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import Ajv from 'ajv'
const read = path => JSON.parse(readFileSync(new URL('../../'+path, import.meta.url)))
test('общие примеры соответствуют протоколу v1', () => {
  const validate = new Ajv().compile(read('contracts/inventory.v1.schema.json'))
  const {valid,invalid} = read('tests/fixtures/messages.json')
  for(const message of valid) assert.equal(validate(message),true, JSON.stringify(validate.errors))
  for(const message of invalid) assert.equal(validate(message),false)
})
