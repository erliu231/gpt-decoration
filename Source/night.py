# Render a 12-second looping scene on a lit projection mesh and a separate 3D particle pass.
import moderngl as m,numpy as np, subprocess as sp, imageio_ffmpeg as ff,math
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[1]
c=m.create_standalone_context()
def prog(v,f):
    return c.program(vertex_shader='#version 330\n'+v,fragment_shader='#version 330\n'+f)
mesh=prog('''
in vec2 uv;
out vec2 st;out vec2 shade;
uniform float a;
float S(float lo,float hi,float x){return smoothstep(0.,1.,(x-lo)/(hi-lo));}
float spot(vec2 center,vec2 r){vec2 d=(uv-center)/r;return exp(-dot(d,d));}
mat2 R(float q){return mat2(cos(q),sin(q),-sin(q),cos(q));}
void main(){
 st=uv; float x=uv.x,y=uv.y;
 vec3 p=vec3(uv,0.);
 float breath=-cos(3.*a)+.11*sin(6.*a);
 float sway=sin(2.*a-.4);
 float body=spot(vec2(658,323),vec2(110,164));
 float head=S(502.,581.,x)*S(791.,710.,x)*S(38.,84.,y)*S(302.,211.,y);
 vec2 pivot=vec2(664,228);
 p.xy+=(R(.014*sway)*(uv-pivot)-(uv-pivot))*head;
 p.xy+=vec2(1.2*sway,-2.6*breath)*(body*(1.-head)+head);
 p.z+=body*4.*breath;
 // Two articulated bat wings, rotating out of the picture plane.
 float left=S(580.,457.,x)*S(125.,218.,y)*S(523.-.32*(x-64.),445.-.30*(x-64.),y)*S(-5.,80.,x);
 float right=S(677.,770.,x)*S(943.,878.,x)*S(115.+.84*(x-670.),213.+.84*(x-670.),y)*S(449.+.74*(x-770.),385.+.74*(x-770.),y);
 float side=x<630.?-1.:1.;
 vec3 d=vec3(uv-vec2(637.,297.),-abs(x-637.)*.34);
 vec3 orig=d;
 float len=abs(d.x)/550.;
 float roll=2.*a-1.19*len;
 d.xy=R(side*(.030*sin(roll)+.005*sin(2.*roll+.7)))*d.xy;
 d.xz=R(side*.034*cos(roll))*d.xz;
 d.z+=8.*len*sin(roll+y*.02);
 d.y+=len*3.6*sin(roll+.013*y);
 p+=(left+right)*(d-orig+vec3(0.,-1.8*breath,0.));
 float hair=S(638.,495.,x)*S(194.,285.,x)*S(246.,394.,y)*S(618.,480.,y);
 float train=S(650.,339.,x)*S(491.,610.,y)*S(985.,876.,y);
 float chiffon=S(538.,300.,x)*S(0.,50.,x)*S(478.,570.,y)*S(816.,628.,y);
 float wind=3.*a+x*.010+.67*sin(y*.042+x*.02);
 p.y+=hair*(9.*sin(wind)+2.*cos(5.*a+x*.032));
 p.x+=hair*6.*cos(wind-.3);
 float fold=2.*a+x*.013-y*.007;
 p.y+=(train*5.+chiffon*7.)*(sin(fold)+.32*cos(4.*a+x*.021+y*.017));
 p.z+=train*13.*sin(fold)+hair*11.*cos(wind+.4);
 p.x+=train*4.*cos(fold+.013*y);
 shade=vec2((left+right)*sin(roll-.014*y)*.08+hair*.054*cos(wind)+train*.045*sin(fold),body);
 float w=1.-p.z/2750.;
 p.xy-=vec2(629.,365.)*(1.-w);
 gl_Position=vec4(p.xy/vec2(793.,496.)-w,0.,w);
}''','''
uniform sampler2D art;
uniform float a;
in vec2 st;in vec2 shade;out vec4 col;
float sq(vec2 d){return dot(d,d);}
float hash(vec2 v){vec3 p=fract(v.xyx*vec3(.1031,.1030,.0973));p+=dot(p,p.yxz+33.33);return fract((p.x+p.y)*p.z);}
float noise(vec2 v){vec2 i=floor(v),f=fract(v); f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+1.),f.x),f.y);}
void main(){
 vec2 pos=st/vec2(1586,992);
 vec3 color=texture(art,pos).rgb;
 color*=1.+shade.x;
 float glow=exp(-sq((st-vec2(1217,96))/vec2(242,145)));
 color+=vec3(.052,.050,.070)*glow*(.54+.46*cos(2.*a));
 float mist=smoothstep(727.,1001.,st.x)*smoothstep(284.,627.,st.y);
 vec2 drift=vec2(1.7*sin(a),.3*cos(a));
 vec2 z=st*vec2(.006,.027);
 float fog=noise(z+drift)+.43*noise(z*2.83+1.72*drift)+.18*noise(z*5.27+1.8*drift);
 color+=vec3(.061,.070,.090)*mist*smoothstep(.48,1.44,fog);
 // The amber windows flicker independently.
 color+=vec3(.17,.094,.05)*smoothstep(.025,.13,color.r-color.b)*step(840.,st.x)*sin(4.*a+st.y*.3+st.x*.6);
 color+=vec3(.120,.075,.16)*exp(-sq((st-vec2(730,613))/vec2(12,26)))*(.5+.5*sin(3.*a));
 col=vec4(color,1.);
}''')
dust=prog('''
uniform float a;
in vec4 seed; out float lum;out float side;
void main(){
 float f=a/6.2831853;
 float d=seed.z;
 float phase=fract(f+seed.y);
 float z=0.4+.96*d;
 vec3 p=vec3((seed.x-.5)*1.5,(phase-.5)*1.44,z);
 p.x-=.45*(phase-.5);
 p.x+=.036*sin(a*2.+9.*d+seed.w);
 p.z+=.06*cos(a+6.*seed.x);
 gl_Position=vec4(p.xy*2.,0.,p.z);
 gl_PointSize=clamp(9./p.z+2.*seed.w,5.,25.);
 float visibility=smoothstep(0.,.13,phase)*(1.-smoothstep(.87,1.,phase));
 lum=visibility*(.29+.24*cos(3.*a+seed.w*31.))*(.35+.95*seed.w);
 side=seed.w;
}''','''
in float lum,side;out vec4 col;
void main(){
 vec2 v=gl_PointCoord*2.-1.;
 float d=dot(v,v);
 float s=exp(-d*65.)+.19*exp(-d*5.);
 if(side>.85)s+=.4*exp(-35.*abs(v.x*v.y)-4.*d);
 col=vec4(vec3(.83,.73,1.)*lum*s,1.);
}''')
def vertices():
    x=np.linspace(-30,1616,561,dtype='f');y=np.linspace(-30,1022,357,dtype='f')
    verts=np.stack(np.meshgrid(x,y),axis=-1)
    i=np.arange(len(y)*len(x),dtype='i').reshape(len(y),-1)[:-1,:-1].ravel()
    n=len(x)
    idx=i[:,None]+np.array([0,1,n,n,1,n+1],dtype='i')[None,:]
    return c.vertex_array(mesh,[(c.buffer(verts.tobytes()),'2f','uv')],c.buffer(idx.tobytes()))
va=vertices()
particles=c.vertex_array(dust,[(c.buffer(np.random.default_rng(644).random((365,4),dtype='f').tobytes()),'4f','seed')])
pic=Image.open(root/'Assets/night.png').convert('RGB')
tex=c.texture(pic.size,3,pic.tobytes());tex.repeat_x=tex.repeat_y=False;tex.use()
c.enable(m.PROGRAM_POINT_SIZE)
c.blend_func=m.ONE,m.ONE
w,h=2560,1600
fb=c.simple_framebuffer((w,h),components=3);fb.use()
def frame(i):
    c.disable(m.BLEND)
    mesh['a']=dust['a']=math.tau*i/360
    va.render()
    c.enable(m.BLEND); particles.render(m.POINTS)
    return fb.read(components=3)
cmd=[ff.get_ffmpeg_exe(),'-hide_banner','-loglevel','error','-y','-f','rawvideo','-pix_fmt','rgb24','-s','2560x1600','-framerate','30','-i','-','-an','-c:v','libx264','-threads','8','-pix_fmt','yuv420p','-preset','veryfast','-crf','16','-movflags','+faststart',str(root/'月影白龙.mp4')]
enc=sp.Popen(cmd,stdin=sp.PIPE)
for i in range(360):
    b=frame(i)
    enc.stdin.write(b)
    if i in [0,53,147]:Image.frombytes('RGB',(w,h),b).resize((960,600)).save(root/('检查/scene%d.jpg'%i),quality=94)
enc.stdin.close();assert enc.wait()==0
sp.run([cmd[0],'-loglevel','error','-y','-i',cmd[-1],'-vf','scale=1440:900:flags=lanczos','-pix_fmt','yuv420p','-c:v','libx264','-crf','16','-preset','fast','-movflags','+faststart',str(root/'Assets/loop.mp4')],check=True)

