"""Generate serialized HDRP Lit materials and explicit texture references (no Shader.Find at runtime)."""
from pathlib import Path
import ast,sys,hashlib
base=Path(sys.argv[1]).absolute();root=base/'Resources/ApartmentArt';dir=root/'Materials';dir.mkdir(exist_ok=True)
src=ast.parse((Path(__file__).parent/'room_helpers.py').read_text())
palette=next(ast.literal_eval(n.value) for n in src.body if isinstance(n,ast.Assign) and isinstance(n.targets[0],ast.Name) and n.targets[0].id=='PALETTE')
def guid(p):return hashlib.sha256(('StreamerLifeTrue/v1/'+p.relative_to(base.parent).as_posix()).encode()).hexdigest()[:32]
for name,(hexcol,rough,metal) in palette.items():
 pattern={'Accent':'Plaster','Walnut':'Wood'}.get(name,name)
 def texture(suffix):return next((p for p in root.glob(str(pattern)+'_'+suffix+'.*') if p.suffix.lower() in ('.png','.jpg')),None)
 color=texture('Color');norm=texture('Normal');mask=texture('Mask')
 if name=='Ceiling':
  # Fine real plaster normal only. The original ceiling albedo/roughness and authored palette stay unchanged.
  norm=root/'Plaster_Normal.jpg'
 # Fingerprinted source .meta states exactly which data is linear and which file is encoded as sRGB.
 rgb=[int(hexcol[i:i+2],16)/255 for i in (1,3,5)];t=[f'%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  serializedVersion: 8\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_Name: {name}\n  m_Shader: {{fileID: 4800000, guid: 6e4ae4064600d784cac1e41a9e6f2e59, type: 3}}\n  m_Parent: {{fileID: 0}}\n  m_ModifiedSerializedProperties: 0\n  m_ValidKeywords:']
 keys=['_DISABLE_SSR_TRANSPARENT','_NORMALMAP_TANGENT_SPACE']
 two_sided=name in {'Basket','Plant'}
 if two_sided:keys+=['_DOUBLESIDED_ON']
 if norm:keys+=['_NORMALMAP']
 if mask:keys+=['_MASKMAP']
 t.extend('  - '+k for k in sorted(keys))
 t+=['  m_InvalidKeywords: []','  m_LightmapFlags: 4','  m_EnableInstancingVariants: 1',('  m_DoubleSidedGI: 1' if two_sided else '  m_DoubleSidedGI: 0'),'  m_CustomRenderQueue: 2225','  stringTagMap: {}','  disabledShaderPasses:','  - DistortionVectors','  - TransparentDepthPrepass','  - TransparentDepthPostpass','  - TransparentBackface','  m_SavedProperties:','    serializedVersion: 3','    m_TexEnvs:']
 for prop,file in [('_BaseColorMap',color),('_MaskMap',mask),('_NormalMap',norm)]:
  texture='{fileID: 0}' if not file else '{fileID: 2800000, guid: '+guid(file)+', type: 3}'
  t += ['    - '+prop+':','        m_Texture: '+texture,'        m_Scale: {x: 1, y: 1}','        m_Offset: {x: 0, y: 0}']
 t.extend(['    m_Ints: []','    m_Floats:'])
 for k,v in {'_AORemapMin':0,'_AORemapMax':1,'_Metallic':metal,'_MetallicRemapMin':0,'_MetallicRemapMax':1,'_Smoothness':round(1-rough,3),'_SmoothnessRemapMin':0,'_SmoothnessRemapMax':1,'_MaterialID':1,'_NormalMapSpace':0,'_NormalScale':{'Plaster':.36,'Accent':.36,'OakFloor':.67,'Sofa':.48,'Ceiling':.13}.get(name,1),'_SurfaceType':0,'_ZWrite':1,'_CullMode':0 if two_sided else 2,'_CullModeForward':0 if two_sided else 2,'_StencilRef':0,'_StencilRefDepth':8,'_StencilRefGBuffer':10,'_StencilRefMV':40,'_StencilWriteMask':6,'_StencilWriteMaskDepth':9,'_StencilWriteMaskGBuffer':15,'_StencilWriteMaskMV':41}.items():t.append(f'    - {k}: {v}')
 if two_sided:t+=['    - _DoubleSidedEnable: 1','    - _DoubleSidedNormalMode: 1']
 t+=['    m_Colors:',f'    - _BaseColor: {{r: {rgb[0]:.6f}, g: {rgb[1]:.6f}, b: {rgb[2]:.6f}, a: 1}}',('    - _EmissiveColor: {r: 32, g: 27, b: 20, a: 1}' if name=='GlobeGlass' else '    - _EmissiveColor: {r: 0, g: 0, b: 0, a: 1}'),'  m_BuildTextureStacks: []']
 if two_sided:t.insert(-1,'    - _DoubleSidedConstants: {r: 1, g: 1, b: -1, a: 0}')
 (dir/(name+'.mat')).write_text('\n'.join(t)+'\n')
print(len(palette),'persistent HDRP Lit materials.')
