// Типы моста выводятся из закрытого набора сообщений.
import { readFileSync, writeFileSync } from 'node:fs'
const schema = JSON.parse(readFileSync('../contracts/inventory.v1.schema.json'))
function type(s) {
  if ('$ref' in s) return s.$ref.split('/').pop()
  if ('const' in s) return JSON.stringify(s.const)
  if (s.enum) return s.enum.map(x=>JSON.stringify(x)).join(' | ')
  if (s.type === 'object') return '{ ' + Object.entries(s.properties)
    .map(([key,value])=>key+': '+type(value)).join('; ')+' }'
  if (s.type === 'array') return 'Array<'+type(s.items)+'>'
  return (s.type === 'integer' ? 'number' : s.type) + (s.nullable?' | null':'')
}
const output = '// Из inventory.v1.schema.json, обновляется node generate.mjs\n'+
  'export type AppSummary = '+type(schema.definitions.AppSummary)+'\n'+
  'export type Message =\n  | '+schema.oneOf.map(type).join('\n  | ')+'\n'
if(process.argv.includes('--check')){
  if(readFileSync('src/messages.ts','utf8').replaceAll('\r','') !== output)
    throw Error('Обновите типы командой node generate.mjs')
} else writeFileSync('src/messages.ts', output)
