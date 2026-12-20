// Запуск из zero-trace после dotnet publish. Проверяем манифест в самом EXE.
import {test} from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync,readdirSync} from 'node:fs'
import {join} from 'node:path'

const root = process.env.ZT_RELEASE || 'artifacts/ZeroTrace'
const files = () => readdirSync(root,{recursive:true}).map(name=>name.replaceAll('\\','/'))
const forbidden = /(^|\/)(objectlistview|bulkcrapuninstaller|bcu-console|es|uninstallerautomatizer|universaluninstaller|storeapphelper|scripthelper|steamhelper|winupdatehelper|oculushelper)\.(dll|exe)$/i
function manifest(data) {
  const xml = data.toString('utf8').match(/<assembly\s[^>]*>[\s\S]+?<\/assembly>/g) || []
  assert.equal(xml.length,1)
  const levels = [...xml[0].matchAll(/<requestedExecutionLevel\b[^>]*\blevel="([^"]+)"[^>]*>/g)]
  assert.deepEqual(levels.map(match=>match[1]),['asInvoker'])
  assert.match(levels[0][0],/uiAccess="false"/)
}
test('защита отклоняет повышение и помощники BCU',()=>{
  assert.throws(()=>manifest('<assembly version="1"><requestedExecutionLevel level="requireAdministrator" uiAccess="false"/></assembly>'))
  for(const name of ['ObjectListView.dll','worker/es.exe','UniversalUninstaller.exe','UninstallerAutomatizer.exe','BulkCrapUninstaller.exe'])
    assert.ok(forbidden.test(name))
})
test('состав дистрибутива и манифесты поставки',()=>{
  const all=files()
  assert.deepEqual(all.filter(x=>forbidden.test(x)),[])
  assert.deepEqual(all.filter(x=>/\.exe$/i.test(x)).sort(),['ZeroTrace.exe','worker/ZeroTrace.Inventory.exe'])
  for(const item of all.filter(x=>/\.exe$/i.test(x))) manifest(readFileSync(join(root,item)))
  for(const name of ['ЗАПУСК.txt','web/index.html','web/main.js','web/main.css','web/circuit.jpg','web/matrix.jpg',
    'worker/Bcu.ReadAdapter.dll','worker/ZeroTrace.Inventory.dll','worker/ZeroTrace.Contracts.dll',
    'ZeroTrace.Session.dll','Microsoft.Web.WebView2.Wpf.dll','licenses/BCU-Licence.txt','licenses/BCU-NOTICE.txt',
    'licenses/unbounded.txt','licenses/jetbrains-mono.txt','licenses/WebView2-LICENSE.txt','licenses/react.txt'])
      assert.ok(all.includes(name),name)
  for (const name of ['web/index.html','web/main.css']) {
    const source = readFileSync(join(root,name),'utf8')
    assert.doesNotMatch(source,/(?:src=|href=|url\()\s*['"]?https?:/i)
  }
  assert.ok(all.some(x=>x.endsWith('WebView2Loader.dll')))
  assert.ok(all.some(x=>x.endsWith('.woff2')))
})
