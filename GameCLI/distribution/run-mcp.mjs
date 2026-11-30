import {fileURLToPath} from 'node:url';
import {delimiter} from 'node:path';
process.env.GAMECLI_UNITY_CLI=fileURLToPath(new URL('./tools/legacy-unity-cli/UnityCLI.exe',import.meta.url));
process.env.GAMECLI_CODE_VERIFY_DLL=fileURLToPath(new URL('./tools/code-verify/CodeVerify.dll',import.meta.url));
process.env.PATH=fileURLToPath(new URL('./runtime/',import.meta.url))+delimiter+process.env.PATH;
process.env.GAMECLI_ACTOR='local';
for(const key of ['PGHOST','PGPORT','PGDATABASE','PGUSER','PGPASSWORD','SSH_HOST','SSH_PORT','SSH_USER','SSH_PASSWORD','SSH_HOST_SHA256'])delete process.env[key];
await import('./GameCLI/integrations/codex/server/stdio.mjs');
