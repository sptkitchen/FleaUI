"""Build the Kitchen Item Studio shader and reflection map for Unity 6000.5.7f1.
The bundles are generated from code with Unity 6 field definitions. Three
serialized type hashes are checked against the installed game's class table.
No game textures, materials, shader programs or other assets are included.
"""
from pathlib import Path
import ctypes as ct
import hashlib, math, struct, sys
import lz4.block
import UnityPy

base = Path(__file__).resolve().parent
if len(sys.argv) != 2:
    raise SystemExit('Usage: python build.py <SPT root>')
game = Path(sys.argv[1])
source = (base/'PreviewWhites.hlsl').read_bytes()
d3d = ct.WinDLL('d3dcompiler_47.dll',winmode=0x800)
p=ct.c_void_p
sz=ct.c_size_t
u=ct.c_uint32
s=ct.c_char_p
out=ct.POINTER(p)
d3d.D3DCompile.argtypes=[s,sz,s,p,p,s,s,u,u,out,out]
d3d.D3DStripShader.argtypes=[p,sz,u,out]
def take(blob):
    if not blob: return b''
    vt=ct.cast(blob,ct.POINTER(ct.POINTER(p))).contents
    addr=ct.WINFUNCTYPE(p,p)(vt[3])(blob)
    n=ct.WINFUNCTYPE(sz,p)(vt[4])(blob)
    data=ct.string_at(addr,n)
    ct.WINFUNCTYPE(u,p)(vt[2])(blob)
    return data

def compile_dx(entry,profile):
    shader,err,clean=p(),p(),p()
    rc=d3d.D3DCompile(source,len(source),b'PreviewWhites.hlsl',None,None,entry,profile,0x8800,0,ct.byref(shader),ct.byref(err))
    warnings=take(err)
    if warnings: print(warnings.decode('utf8','replace').strip('\x00'))
    if rc!=0: raise ValueError('HLSL compile failed')
    code=take(shader)
    if d3d.D3DStripShader(code,len(code),7,ct.byref(clean))!=0: raise ValueError('strip failed')
    dxbc=take(clean)
    assert dxbc[:4]==b'DXBC' and struct.unpack_from('<I',dxbc,24)[0]==len(dxbc)
    print(entry,len(dxbc),'bytes')
    return dxbc

vs=compile_dx(b'screen',b'vs_5_0')
ps=compile_dx(b'whites',b'ps_5_0')
ident=hashlib.sha256(vs+ps+b'StudioWhites50').digest()
def words(*v):return struct.pack('<'+'I'*len(v),*v)
vers=202012090
def binary(code,stage,tex,samplers,buffers):
    meta=bytes((2,tex,buffers,samplers))+bytes(34)
    return words(vers,stage,2 if stage==16 else 65,0,0,1 if stage==16 else 8,0,len(meta)+len(code))+meta+code+bytes(2)+words(0,0)

cb=b'$Globals'
items=[words(vers,1,0,0,0,0,0),binary(vs,16,0,0,0),
       words(vers,2,0,0,0,0,len(cb))+cb+words(32,0,0,0),
       binary(ps,18,2,0,1)]
start=4+12*len(items)
entries=b''
for item in items:
    entries+=words(start,len(item),0)
    start+=len(item)
raw=words(len(items))+entries+b''.join(items)
data=lz4.block.compress(raw,store_size=False)
names=['$Globals','_AFMGrade','_AFMSource','_CameraDepthTexture','_StudioDepth']
def program(t=0):
    cp={'m_'+k:[] for k in ('VectorParams','MatrixParams','TextureParams','BufferParams','ConstantBuffers','ConstantBufferBindings','UAVParams','Samplers')}
    block=dict(m_SubPrograms=[],m_PlayerSubPrograms=[],m_ParameterBlobIndices=[],m_CommonParameters=cp,m_SerializedKeywordStateMask=[])
    if not t: return block
    start=0 if t==16 else 2
    stage=dict(m_BlobIndex=start+1,m_KeywordIndices=[],m_ShaderRequirements=1101803,m_GpuProgramType=t)
    block.update(m_SerializedKeywordStateMask=[0,1,2,3],m_PlayerSubPrograms=[[],[],[],[stage]],m_ParameterBlobIndices=[[],[],[],[start]])
    if start==2:
        cp['m_TextureParams']=[dict(m_NameIndex=2+i,m_Index=i,m_SamplerIndex=-1,m_MultiSampled=False,m_Dim=2) for i in range(2)]
        vec=[dict(m_NameIndex=1+3*i,m_Index=16*i,m_ArraySize=0,m_Type=0,m_Dim=4) for i in range(2)]
        cp['m_ConstantBuffers']=[dict(m_NameIndex=0,m_MatrixParams=[],m_VectorParams=vec,m_StructParams=[],m_Size=32,m_IsPartialCB=True)]
        cp['m_ConstantBufferBindings']=[dict(m_NameIndex=0,m_Index=0,m_ArraySize=1)]
    return block

def val(f=0): return dict(val=float(f),name='<noninit>')
tags=dict(tags=[])
st=dict(zClip=val(1),zTest=val(8),zWrite=val(),culling=val(),m_Name='',rtSeparateBlend=False,
    conservative=val(),offsetFactor=val(),offsetUnits=val(),alphaToMask=val(),
    stencilReadMask=val(255),stencilWriteMask=val(255),stencilRef=val(),fogStart=val(),fogEnd=val(),fogDensity=val(),
    fogColor=dict(x=val(),y=val(),z=val(),w=val(),name='<noninit>'),fogMode=-1,gpuProgramID=int.from_bytes(ident[:3],'little'),m_Tags=tags,m_LOD=0,lighting=False)
for i in range(8):
    st['rtBlend'+str(i)]=dict(srcBlend=val(1),destBlend=val(),srcBlendAlpha=val(1),destBlendAlpha=val(),blendOp=val(),blendOpAlpha=val(),colMask=val(15))
for key in ['stencilOp','stencilOpFront','stencilOpBack']:
    st[key]={'pass':val(),'fail':val(),'zFail':val(),'comp':val(8)}
shaderpass=dict(
    m_NameIndices=sorted((name,i) for i,name in enumerate(names)),m_Type=0,m_State=st,m_ProgramMask=6,
    progVertex=program(16),progFragment=program(18),progGeometry=program(),progHull=program(),progDomain=program(),progRayTracing=program(),
    m_HasInstancingVariant=False,m_HasProceduralInstancingVariant=False,m_UseName='',m_Name='',m_TextureName='',m_Tags=tags)
form=dict(m_PropInfo=dict(m_Props=[]),m_SubShaders=[dict(m_Passes=[shaderpass],m_Tags=tags,m_LOD=0)],
          m_KeywordNames=['STEREO_INSTANCING_ON','UNITY_SINGLE_PASS_STEREO','STEREO_MULTIVIEW_ON','STEREO_CUBEMAP_RENDER_ON'],m_KeywordFlags=[0,0,0,0],m_Name='Hidden/Kitchen/PreviewWhites',m_CustomEditorName='',m_FallbackName='',
          m_Dependencies=[],m_CustomEditorForRenderPipelines=[],m_DisableNoSubshadersMessage=False)
shader=dict(m_Name='',m_ParsedForm=form,platforms=[4],offsets=[[0]],compressedLengths=[[len(data)]],
    decompressedLengths=[[len(raw)]],compressedBlob=list(data),stageCounts=[2],m_Dependencies=[],m_NonModifiableTextures=[],m_ShaderIsBaked=True,
    m_AssetGUID={f'data[{i}]':v for i,v in enumerate(struct.unpack('<4I',ident[:16]))},m_AssetLocalIdentifierInFile=4800000)
def ref(i): return dict(m_FileID=0,m_PathID=i)
def entry(i):return dict(preloadIndex=0,preloadSize=1 if i else 0,asset=ref(i))
from UnityPy.files.BundleFile import BundleFile
from UnityPy.streams import EndianBinaryReader, EndianBinaryWriter
from UnityPy.helpers import TypeTreeHelper
from UnityPy.helpers.Tpk import get_typetree_node
from UnityPy.enums import ClassIDType

version='6000.5.7f1'
class ReadMetadata(BundleFile):
    def read_files(self,reader,directory):
        reader.Position=0
        assert self.version_engine==version
        header=reader.read_bytes(48)
        assert struct.unpack_from('>I',header,8)[0]==23
        self.meta=reader.read_bytes(struct.unpack_from('>I',header,20)[0])

assets=game/'EscapeFromTarkov_Data'
def catalog_for(name):
    source=assets/'StreamingAssets/Windows'/name
    return ReadMetadata(EndianBinaryReader(source.read_bytes()),UnityPy.Environment(),name=name).meta
catalog=catalog_for('shaders')
cube_catalog=catalog_for('cubemaps')
metadata=UnityPy.load(str(assets/'globalgamemanagers.assets'))
template=next(o.assets_file for o in metadata.objects if o.type.name=='Shader')
assert template.unity_version==version and template._m_target_platform==19
assert template.header.version==23 and not template._enable_type_tree
def type_hash(cid):
    table=cube_catalog if cid==89 else catalog
    key=struct.pack('<IBh',cid,0,-1)
    assert table.count(key)==1
    offset=table.index(key)+len(key)
    return table[offset:offset+16]
assert type_hash(48)==next(t.old_type_hash for t in template.types if t.class_id==48)
def encode(cid,d):
    writer=EndianBinaryWriter(endian='<')
    TypeTreeHelper.write_typetree(d,get_typetree_node(ClassIDType(cid),template.version),writer)
    return writer.bytes
def pad(s,n):
    return s+bytes(-len(s)%n)
def text(s):
    return s.encode('ascii')+b'\0'
# Exact-version player format with type tree disabled, as in the client's
# globalgamemanagers.assets. The container has no external or script refs.
def bundle(filename, asset, cid, payload):
    sid=500059
    label='kitchenstudio'+filename.lower()
    manifest=dict(m_Name=label,m_PreloadTable=[ref(sid)],
        m_Container=[('assets/kitchen/'+asset,entry(sid))],m_MainAsset=entry(0),m_RuntimeCompatibility=1,m_AssetBundleName=label,
        m_Dependencies=[],m_IsStreamedSceneAssetBundle=False,m_ExplicitDataLayout=0,m_PathFlags=7,m_SceneHashes=[])
    entries=[(142,1,manifest),(cid,sid,payload)]
    meta=text(version)+struct.pack('<IBI',19,0,len(entries))
    for kind,_,_ in entries:
        meta+=struct.pack('<IBh',kind,0,-1)+type_hash(kind)
    meta+=words(len(entries))
    body=b''
    for j,(kind,path,item) in enumerate(entries):
        value=encode(kind,item)
        meta=pad(meta,4)+struct.pack('<qqII',path,len(body),len(value),j)
        body=pad(body+value,8)
    meta+=words(0,0,0)+b'\0'
    start=48+len(pad(meta,16))
    header=struct.pack('>IIIIIIqqq',0,0,23,0,0,len(meta),start+len(body),start,0)
    cab=header+pad(meta,16)+body
    name='CAB-'+hashlib.sha256(cab).hexdigest()[:32]
    info=bytes(16)+struct.pack('>IIIHIqqI',1,len(cab),len(cab),0,1,0,len(cab),4)+text(name)
    prefix=text('UnityFS')+struct.pack('>I',8)+text('5.x.x')+text(version)
    total=len(pad(prefix+bytes(20),16))+len(pad(info,16))+len(cab)
    result=pad(prefix+struct.pack('>QIII',total,len(info),len(info),0x240),16)+pad(info,16)+cab
    assert len(result)==total
    check=UnityPy.load(result)
    objects={o.path_id:o.read_typetree() for o in check.objects}
    assert objects=={1:manifest,sid:payload}
    if cid==48:
        assert lz4.block.decompress(bytes(objects[sid]['compressedBlob']),uncompressed_size=len(raw))==raw
    outpath=base/(filename+'.bundle')
    outpath.write_bytes(result)
    print('Verified',version,outpath,hashlib.sha256(result).hexdigest())

def studio(x,y,z):
    # Neutral overhead strip, side cards and lower bounce. Use the same
    # directional function at the edges of all six faces.
    length=math.sqrt(x*x+y*y+z*z)
    x,y=x/length,y/length
    def edge(d,width,feather):
        t=max(0,min(1,(width-abs(d))/feather+.5))
        return t*t*(3-2*t)
    top=edge(y-.78,.14,.09)*edge(x,.58,.08)
    side=edge(abs(x)-.87,.055,.05)*edge(y,.38,.12)
    low=edge(y+.62,.11,.13)*edge(x,.72,.12)
    return min(1,.032+.045*(y+1)+top*.9+side*.72+low*.23)

def strip_lights(n=64):
    # RGBA32, face-major, full mip chain per face. Average linear radiance
    # before encoding each level as sRGB for the Unity cubemap sampler.
    assert n>0 and n&(n-1)==0
    data=bytearray()
    coords=[(2*i+1)/n-1 for i in range(n)]
    for face in range(6):
        level=[studio(*((1,-v,-u),(-1,-v,u),(u,1,v),(u,-1,-v),(u,-v,1),(-u,-v,-1))[face])
               for v in coords for u in coords]
        size=n
        while True:
            for l in level:
                c=round(255*(1.055*l**(1/2.4)-.055))
                data.extend((c,c,c,255))
            if size==1: break
            level=[(level[k]+level[k+1]+level[k+size]+level[k+size+1])*.25
                   for y in range(0,size,2) for k in range(y*size,(y+1)*size,2)]
            size//=2
    stride=4*sum((n>>i)**2 for i in range(n.bit_length()))
    assert len(data)==6*stride
    return dict(m_Name='Kitchen Studio Strip Lights',m_IsAlphaChannelOptional=False,
        m_Width=n,m_Height=n,m_CompleteImageSize=stride,m_MipsStripped=0,m_TextureFormat=4,
        m_MipCount=n.bit_length(),m_IsReadable=False,m_IsPreProcessed=False,m_IgnoreMipmapLimit=True,
        m_MipmapLimitGroupName='',m_StreamingMipmaps=False,m_StreamingMipmapsPriority=0,
        m_ImageCount=6,m_TextureDimension=4,m_TextureSettings=dict(m_FilterMode=2,m_Aniso=0,
        m_MipBias=0.,m_WrapU=1,m_WrapV=1,m_WrapW=1),m_LightmapFormat=0,m_ColorSpace=1,
        m_PlatformBlob=[],m_StreamData=dict(offset=0,size=0,path=''),m_SourceTextures=[ref(0)]*6,
        **{'image data':bytes(data)})

bundle('PreviewWhites','previewwhites.shader',48,shader)
bundle('StudioReflections','striplights.cubemap',89,strip_lights())
