// Read-only resource provenance using the existing project database connection and original manifest reader contract.
import {readFile, writeFile} from 'node:fs/promises';
import {createHash} from 'node:crypto';
import {openDatabase} from '../../../../../../../integrations/codex/server/database.mjs';

const root = new URL('../../../../', import.meta.url);
const inputs = JSON.parse(await readFile(new URL('inputs.json', import.meta.url), 'utf8'));
const ids = [...new Set(inputs.images.flatMap(row => [row.sourceAssetID, row.parentAssetId]))];
const database = await openDatabase();
const client = await database.pool.connect();
try {
  await client.query('BEGIN READ ONLY');
  const result = await client.query(
    'SELECT id,name,source,asset FROM miniwow_resources.resource_search WHERE id=ANY($1::text[])', [ids]);
  await client.query('COMMIT');
  await writeFile(new URL('resource-source-rows.json', import.meta.url), JSON.stringify(result.rows, null, 2));
  const manifest = await readFile(new URL('research/chapter-two-original/DefaultPackage_106.202611191278.bytes', root));
  const sources = [];
  for (const image of inputs.images) {
    const actual = result.rows.find(row => row.id === image.sourceAssetID);
    const parent = result.rows.find(row => row.id === image.parentAssetId);
    if (!actual || !parent || actual.source.id !== image.sourceId || parent.source.id !== image.sourceId
      || actual.source.integrity !== 'verified' || actual.source.sha256 !== actual.source.expected_sha256
      || actual.asset.parent_asset_id !== image.parentAssetId || actual.asset.package_id !== image.key.split('/')[0]
      || actual.asset.metadata.id !== image.key.split('/')[1])
      throw Error('Original image or bundle identity is not verified: ' + image.key);
    if (sources.some(row => row.sourceId === image.sourceId)) continue;
    const bundleName = actual.source.path.split('/').at(-1).replace(/_[0-9a-f]{32}\.bundle$/, '.bundle');
    const encoded = Buffer.from(bundleName);
    const length = Buffer.alloc(2);
    length.writeUInt16LE(encoded.length);
    const position = manifest.indexOf(Buffer.concat([length, encoded]));
    if (position < 0) throw Error('Original bundle missing from selected version manifest');
    let cursor = position + 2 + encoded.length;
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
    if (!actual.source.path.endsWith('_' + md5 + '.bundle') || actual.source.size !== size)
      throw Error('Original bundle and manifest size/hash mismatch');
    sources.push({sourceId: image.sourceId, originalVersion: 'DefaultPackage_106.202611191278',
      manifestSha256: createHash('sha256').update(manifest).digest('hex'),
      bundle: {...actual.source, manifestMd5: md5, manifestCrc: crc, manifestUnityCrc: unityCrc},
      serializedFile: parent.asset.serialized_file, packagePathId: parent.asset.path_id});
  }
  await writeFile(new URL('verified-source-packages.json', import.meta.url), JSON.stringify(sources, null, 2));
  console.log(JSON.stringify({records: result.rows.length, packages: sources.length, verified: true}));
} finally {
  client.release();
  await database.close();
}
