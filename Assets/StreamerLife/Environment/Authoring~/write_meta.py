"""Generate stable Unity GUIDs once for this module's clean import, retaining existing metas."""
from pathlib import Path
import hashlib,sys
root=Path(sys.argv[1]).absolute()
def guid(p):return hashlib.sha256(('StreamerLifeTrue/v1/'+p.relative_to(root.parent).as_posix()).encode()).hexdigest()[:32]
def meta(p):
 h='fileFormatVersion: 2\nguid: '+guid(p)+'\n'
 if p.is_dir():return h+'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
 suffix=p.suffix
 if suffix in ('.jpg','.png'):
  norm='_Normal' in p.name; lin=norm or '_Mask' in p.name
  return h+f'''TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: {int(not lin)}
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  maxTextureSize: 1024
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 4
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 1
  compressionQuality: 70
  textureFormat: 1
  textureType: {1 if norm else 0}
  textureShape: 1
  alphaSource: {0 if suffix=='.jpg' else 1}
  alphaIsTransparency: 0
  textureCompression: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
'''
 kind='MonoImporter' if suffix=='.cs' else 'TextScriptImporter' if suffix in ('.txt','.bytes') else 'NativeFormatImporter' if suffix=='.mat' else 'DefaultImporter'
 return h+kind+':\n  externalObjects: {}\n'+('  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n' if suffix=='.cs' else '  mainObjectFileID: 2100000\n' if suffix=='.mat' else '')+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
for p in [root,*sorted(root.rglob('*'))]:
 if any(x.endswith('~') for x in p.parts) or p.suffix=='.meta':continue
 dst=Path(str(p)+'.meta')
 if not dst.exists():dst.write_text(meta(p))
