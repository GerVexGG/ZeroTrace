import { build } from 'esbuild'
import { copyFileSync, mkdirSync } from 'node:fs'
import './generate.mjs'

mkdirSync('dist', {recursive:true})
for (const name of ['circuit','matrix'])
  copyFileSync('../../18-nox-'+name+'.jpg','dist/'+name+'.jpg')
copyFileSync('index.html','dist/index.html')
await build({
  entryPoints:['src/main.tsx'],outdir:'dist',bundle:true,minify:true,legalComments:'eof',
  target:'chrome115',jsx:'automatic',loader:{'.woff2':'file','.woff':'file'},
  external:['./circuit.jpg','./matrix.jpg'],assetNames:'fonts/[name]-[hash]',
  define:{'process.env.NODE_ENV':'"production"'}
})
