import { build } from 'esbuild';
await build({entryPoints:['src/auth-bridge.ts'],bundle:true,format:'esm',platform:'browser',target:'es2022',minify:true,outfile:'public/auth-bridge.js',legalComments:'none'});
await build({entryPoints:['src/analytics.ts'],bundle:true,format:'iife',platform:'browser',target:'es2022',minify:true,outfile:'public/analytics.js',legalComments:'none'});
