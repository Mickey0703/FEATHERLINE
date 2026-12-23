import { spawnSync } from 'node:child_process';
import { mkdirSync, readdirSync, statSync } from 'node:fs';
import { join } from 'node:path';

const csc = join(process.env.SystemRoot, 'Microsoft.NET/Framework64/v4.0.30319/csc.exe');
const [mode, ...args] = process.argv.slice(2).filter(x => x !== '--');
function run(cmd, args) {
  const child = spawnSync(cmd, args, {stdio:'inherit', windowsHide:true});
  if (child.error) throw child.error;
  if (child.status !== 0) process.exit(child.status ?? 1);
}
function sources(dir) {
  if (statSync(dir).isFile()) return [dir];
  return readdirSync(dir).filter(f => f.endsWith('.cs')).map(f => join(dir, f));
}
const common = ['/nologo','/codepage:65001','/warnaserror+'];
const core = sources('Game/Assets/FeatherLine/Core');
if (mode === 'test') {
  mkdirSync('Builds/Tests', { recursive:true });
  const out = 'Builds/Tests/Checks.exe';
  run(csc, [...common, '/out:'+out, ...core, ...(args.length ? args : ['Tests']).flatMap(sources)]);
  run(out, []);
} else if (mode === 'build') {
  mkdirSync('Builds/FlightLab', { recursive:true });
  const out = 'Builds/FlightLab/FeatherLine.exe';
  run(csc,[...common,'/optimize+','/target:winexe','/platform:x64','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/out:'+out,...core,...sources('FlightLab')]);
  console.log('Built Windows x64: '+out);
} else throw Error('Expected test or build');
