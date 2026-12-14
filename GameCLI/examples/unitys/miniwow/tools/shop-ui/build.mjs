// Keep the historical entry point on the full shop source generation path.
import {execFileSync} from 'node:child_process';
import {fileURLToPath} from 'node:url';

const script = fileURLToPath(new URL('../shop-market-system/configure.py', import.meta.url));
execFileSync('python', ['-X', 'utf8', script, '--write'], {stdio: 'inherit'});
