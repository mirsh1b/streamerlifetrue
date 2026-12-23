from pathlib import Path
import uuid
P=Path(__file__).resolve().parents[1]/'Resources/StreamerAudio/ApartmentMix.mixer'
def g(n):return uuid.uuid5(uuid.NAMESPACE_URL,'https://github.com/mirsh1b/streamerlifetrue/audio/'+n).hex
def ref(i):return '{fileID: %s}'%i
names=['Master','Room','UI'];vol=['MasterDb','RoomDb','UiDb'];s='%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'
def header(cid,ident,ty,hide):return f'--- !u!{cid} &{ident}\n{ty}:\n  m_ObjectHideFlags: {hide}\n  m_CorrespondingSourceObject: '+ref(0)+'\n  m_PrefabInstance: '+ref(0)+'\n  m_PrefabAsset: '+ref(0)+'\n'
s+=header(241,24100000,'AudioMixerController',0)+f'  m_Name: ApartmentMix\n  m_OutputGroup: {ref(0)}\n  m_MasterGroup: {ref(24300000)}\n  m_Snapshots:\n  - {ref(24500000)}\n  m_StartSnapshot: {ref(24500000)}\n  m_SuspendThreshold: -80\n  m_EnableSuspend: 1\n  m_UpdateMode: 0\n  m_ExposedParameters:\n'
s+=''.join(f'  - guid: {g(n+"volume")}\n    name: {v}\n' for n,v in zip(names,vol))
s+='  m_AudioMixerGroupViews:\n  - guids:\n'+''.join('    - '+g(n+'group')+'\n'for n in names)+'    name: Apartment\n  m_CurrentViewIndex: 0\n  m_TargetSnapshot: '+ref(24500000)+'\n'
for i,n in enumerate(names):
 s+=header(243,24300000+i,'AudioMixerGroupController',0)+f'  m_Name: {n}\n  m_AudioMixer: {ref(24100000)}\n  m_GroupID: {g(n+"group")}\n'
 s+=('  m_Children:\n  - '+ref(24300001)+'\n  - '+ref(24300002)+'\n') if i==0 else '  m_Children: []\n'
 s+=f'  m_Volume: {g(n+"volume")}\n  m_Pitch: {g(n+"pitch")}\n  m_Send: {g(n+"send")}\n  m_Effects:\n  - {ref(24400000+i)}\n  m_UserColorIndex: {i}\n  m_Mute: 0\n  m_Solo: 0\n  m_BypassEffects: 0\n'
 s+=header(244,24400000+i,'AudioMixerEffectController',3)+f'  m_Name: \n  m_EffectID: {g(n+"fx")}\n  m_EffectName: Attenuation\n  m_MixLevel: {g(n+"mix")}\n  m_Parameters: []\n  m_SendTarget: {ref(0)}\n  m_EnableWetMix: 0\n  m_Bypass: 0\n'
s+=header(245,24500000,'AudioMixerSnapshotController',0)+f'  m_Name: Apartment\n  m_AudioMixer: {ref(24100000)}\n  m_SnapshotID: {g("initial")}\n  m_FloatValues:\n'
s+=''.join(f'    {g(n+"volume")}: 0\n    {g(n+"pitch")}: 1\n' for n in names)+'  m_TransitionOverrides: {}\n'
P.write_text(s)
