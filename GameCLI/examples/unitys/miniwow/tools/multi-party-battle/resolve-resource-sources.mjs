import {readFile, writeFile, mkdir} from 'node:fs/promises';
import {openDatabase} from '../../../../../integrations/codex/server/database.mjs';
import {createHash} from 'node:crypto';

const group = process.argv[2] || 'recruit';
if (!['recruit', 'equipment', 'deployment'].includes(group)) throw Error('Unsupported source mapping group');
const project = new URL('../../', import.meta.url);
const digest = bytes => createHash('sha256').update(bytes).digest('hex');
let mappings;
if (group === 'deployment') {
  const installPath = 'client/Library/GameCLI/MultiPartyBattle/native-deployment-install.json';
  const installedBytes = await readFile(new URL(installPath, project));
  const installed = JSON.parse(installedBytes);
  if (!installed.applied?.ok || installed.applied.dryRun !== false
      || installed.applied.resourceMap.length !== 59) throw Error('Missing accepted native deployment installation');
  mappings = [];
  for (const resource of installed.applied.resourceMap) {
    const metadataBytes = await readFile(new URL(resource.sourceMetadata.replaceAll('\\', '/'), project));
    const metadata = JSON.parse(metadataBytes);
    const sourceBytes = await readFile(new URL(resource.source.replaceAll('\\', '/'), project));
    const derivedBytes = await readFile(new URL(resource.output.replaceAll('\\', '/'), project));
    const destinationBytes = await readFile(new URL('client/' + resource.destination, project));
    const destinationMeta = await readFile(new URL('client/' + resource.destination + '.meta', project), 'utf8');
    const guid = destinationMeta.match(/^guid: (\w+)/m)?.[1];
    const border = destinationMeta.match(/spriteBorder: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}/)
      ?.slice(1).map(Number);
    if (metadata.id !== resource.sourceAssetID || metadata.parent_asset_id !== resource.sourceParentAssetID
        || metadata.source_id !== resource.sourceId || metadata.package_id !== resource.packageId
        || metadata.metadata.id !== resource.itemId || metadata.crop_orientation !== 'upright'
        || digest(sourceBytes) !== resource.sourceSha256 || digest(derivedBytes) !== resource.sha256
        || digest(destinationBytes) !== resource.sha256 || guid !== resource.unityGuid
        || JSON.stringify(border) !== JSON.stringify(resource.border)) {
      throw Error('Deployment source/installed sprite identity mismatch: ' + resource.itemId);
    }
    if (resource.reuseExisting && guid !== resource.existingGuid) throw Error('Reused sprite GUID changed');
    mappings.push({...resource, sourceAssetId: metadata.id, parentAssetId: metadata.parent_asset_id,
      sourceMetadataSha256: digest(metadataBytes), packageName: metadata.package_name,
      uiUrl: metadata.ui_url, sprite: metadata.sprite, unityGuid: guid,
      installEvidence: {path: installPath, sha256: digest(installedBytes)},
      conversion: 'Exact original sprite restored to original_size at original offset, with source border; '
        + (resource.reuseExisting ? 'reuse verified installed bytes/GUID without importer changes.'
          : 'new native padded PNG; no replacement art.')});
  }
} else {
  mappings = JSON.parse(await readFile(new URL('./RESOURCE-MAP-' + group + '.json', import.meta.url), 'utf8'));
}
const ids = mappings.flatMap(row => [row.sourceAssetId, row.parentAssetId]);
const database = await openDatabase();
const client = await database.pool.connect();
try {
  await client.query('BEGIN READ ONLY');
  const result = await client.query(
    'SELECT id,name,source,asset FROM miniwow_resources.resource_search WHERE id=ANY($1::text[])', [ids]);
  await client.query('COMMIT');
  const directory = new URL('../../client/Library/GameCLI/MultiPartyBattle/resources/', import.meta.url);
  await mkdir(directory, {recursive: true});
  await writeFile(new URL(group + '-original-source-rows.json', directory), JSON.stringify(result.rows, null, 2));
  const manifestUrl = new URL('../../research/chapter-two-original/DefaultPackage_106.202611191278.bytes', import.meta.url);
  const manifest = await readFile(manifestUrl);
  for (const mapping of mappings) {
    const sourceRow = result.rows.find(row => row.id === mapping.sourceAssetId);
    const parentRow = result.rows.find(row => row.id === mapping.parentAssetId);
    if (!sourceRow || !parentRow) throw Error('Missing original source identity');
    if (group === 'deployment' && (sourceRow.source.id !== mapping.sourceId
        || parentRow.source.id !== mapping.sourceId || sourceRow.asset.parent_asset_id !== mapping.parentAssetId
        || sourceRow.asset.package_id !== mapping.packageId || sourceRow.asset.metadata.id !== mapping.itemId
        || sourceRow.source.integrity !== 'verified' || sourceRow.source.sha256 !== sourceRow.source.expected_sha256
        || !parentRow.asset.serialized_file || typeof parentRow.asset.path_id !== 'string')) {
      throw Error('Deployment catalog/package CAB identity mismatch: ' + mapping.itemId);
    }
    const bundleName = sourceRow.source.path.split('/').at(-1).replace(/_[0-9a-f]{32}\.bundle$/, '.bundle');
    const encodedName = Buffer.from(bundleName);
    const length = Buffer.alloc(2);
    length.writeUInt16LE(encodedName.length);
    const position = manifest.indexOf(Buffer.concat([length, encodedName]));
    if (position < 0) throw Error('Exact original bundle is absent from selected version manifest');
    let cursor = position + 2 + encodedName.length;
    const unityCrc = manifest.readUInt32LE(cursor);
    cursor += 4;
    const readString = () => {
      const size = manifest.readUInt16LE(cursor);
      cursor += 2;
      const value = manifest.subarray(cursor, cursor + size).toString();
      cursor += size;
      return value;
    };
    const md5 = readString();
    const crc = readString();
    const size = Number(manifest.readBigInt64LE(cursor));
    if (!sourceRow.source.path.endsWith('_' + md5 + '.bundle') || sourceRow.source.size !== size)
      throw Error('Original bundle and selected manifest identity mismatch');
    mapping.originalVersion = 'DefaultPackage_106.202611191278';
    mapping.manifestSha256 = createHash('sha256').update(manifest).digest('hex');
    mapping.bundle = {...sourceRow.source, manifestMd5: md5, manifestCrc: crc, manifestUnityCrc: unityCrc};
    mapping.serializedFile = parentRow.asset.serialized_file;
    mapping.packagePathId = parentRow.asset.path_id;
    if (group === 'deployment') mapping.packageContainerPaths = parentRow.asset.container_paths;
  }
  await writeFile(new URL('./RESOURCE-MAP-' + group + '.json', import.meta.url), JSON.stringify(mappings, null, 2) + '\n');
  console.log(JSON.stringify({matched: result.rows.length, requested: ids.length,
    names: result.rows.map(row => row.name), evidence: 'Library/GameCLI/MultiPartyBattle/resources/' + group + '-original-source-rows.json'}));
} finally {
  client.release();
  await database.close();
}
