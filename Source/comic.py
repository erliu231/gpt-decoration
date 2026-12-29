"""Render two synchronized, cel-timed animated margins. No window capture."""
import math,subprocess as sp,moderngl as gl,numpy as np,imageio_ffmpeg
from PIL import Image
from pathlib import Path
base=Path(__file__).resolve().parents[1]
assets=base/'Assets'
glc=gl.create_standalone_context()
W,H=840,1260
fb=glc.simple_framebuffer((W,H),components=3)
fb.use()
def program(vertex,fragment):
 return glc.program(vertex_shader='#version 330\n'+vertex,fragment_shader='#version 330\n'+fragment)
images=[]
for i,f in enumerate(('panels.png','night.png','silver.png')):
 pic=Image.open(assets/f).convert('RGBA')
 tex=glc.texture(pic.size,4,pic.tobytes())
 tex.repeat_x=tex.repeat_y=False
 tex.build_mipmaps()
 tex.filter=(gl.LINEAR_MIPMAP_LINEAR,gl.LINEAR)
 images.append(tex)
for i,tex in enumerate(images):tex.use(i)
bg=program('''
in vec2 v;
out vec2 px;
void main(){gl_Position=vec4(v,0.,1.);px=(v+1.)*vec2(420.,630.);}
''','''
in vec2 px;
out vec4 outColor;
uniform float a;
uniform sampler2D comic,night;
const float TAU=6.2831853;
const vec3 base=vec3(.078,.082,.153);
const vec3 lilac=vec3(.69,.56,1.);
float sq(vec2 x){return dot(x,x);}
float S(float x,float y,float v){return smoothstep(0.,1.,(v-x)/(y-x));}
float hash(vec2 p){vec3 u=fract(vec3(p.xyx)*.1031);u+=dot(u,u.yzx+33.33);return fract((u.x+u.y)*u.z);}
float noise(vec2 p){vec2 g=floor(p),s=fract(p);s=s*s*(3.-2.*s);return mix(mix(hash(g),hash(g+vec2(1,0)),s.x),mix(hash(g+vec2(0,1)),hash(g+1.),s.x),s.y);}
float spark(vec2 d,float radius){
 vec2 p=abs(d)/radius;
 return .8*exp(-2.3*(p.x+p.y)-88.*p.x*p.y)+.22*exp(-sq(p)*3.);
}
vec3 sky(vec2 p){
 vec3 color=base;
 vec2 n=p*vec2(.008,.014)+vec2(sin(a)*.9,cos(a)*.65);
 float cloud=noise(n)*.65+noise(n*2.+a*0.)*.24+noise(n*4.)*.11;
 color+=lilac*(.018+.145*cloud)*exp(-sq((p-vec2(195.,610.))/vec2(250,450)));
 return color;
}
float blink(float time,float start){
 float j=time-start;
 return S(0.,.069,j)*(1.-S(.146,.255,j));
}
float orbit(vec2 d,float rx,float ry,float t,float rot){
 vec2 u=mat2(cos(rot),-sin(rot),sin(rot),cos(rot))*d;
 float dist=(length(u/vec2(rx,ry))-1.)*ry;
 vec2 z=u-vec2(rx*cos(t),ry*sin(t));
 return .28*exp(-dist*dist*2.)+spark(z,15.)*1.36+.24*exp(-sq(z)*.0018);
}
void main(){
 vec2 p=vec2(mod(px.x,420.),px.y);
 float x=p.x,y=p.y,s=a*12./TAU;
 vec3 col=sky(p);
 float edge=min(x,420.-x), rim=S(0.,30.,edge)*S(12.,80.,y)*S(1255.,1180.,y);
 float beat=pow(.5+.5*cos(2.*a-2.3),6.);
 if(px.x<420.){
  // The ink panel follows an eye-line cut. Two matched cels animate a blink.
  float u=102.-.125*x, b=344.-.178*x, d=min(y-u,b-y);
  if(d>-14.){
   vec2 uv=vec2(.548,.5)+vec2((x-210.)/812.,(y-191.)/271.);
   uv+=vec2(.03*sin(a),.021*cos(2.*a));
   uv=clamp(uv,vec2(.002),vec2(.998));
   vec3 opened=texture(comic,vec2(uv.x,(4.+408.*uv.y)/1254.)).rgb;
   vec3 closed=texture(comic,vec2(uv.x,(421.+408.*uv.y)/1254.)).rgb;
   float shut=blink(s,2.14)+blink(s,6.87)+blink(s,10.86)+blink(s,11.23);
   vec3 eye=mix(opened,closed,shut);
   eye+=vec3(.84,.61,1.)*(1.-shut)*(.07+.45*beat)*spark((uv-vec2(.54,.432))*vec2(812.,271.),36.);
   float slant=fract(a/TAU-.37);
   eye+=lilac*.16*exp(-pow(abs((x+y*.43+149.)-879.*slant)/46.,2.));
   col=mix(col,eye*.86,S(0.,1.8,d));
   col+=lilac*.53*exp(-abs(d+6.)*1.25);
  }
  vec2 h=p-vec2(213,573);
  col+=lilac*(orbit(h,169.,169.,a+.54,.0)+.55*orbit(h,179.,179.,-a,.0)+orbit(h,209.,70.,2.*a,-.65))*.74;
  col+=vec3(.25,.22,.49)*exp(-sq(h)*.000025)*(.61+.25*sin(a));
  col+=lilac*1.4*spark(p-vec2(213.,394.),12.);
  col+=lilac*.74*spark(p-vec2(213.,1194.),13.);
 }else{
  float u=135.-.14*x,b=920.-.18*x,d=min(y-u,b-y);
  if(d>-14.){
   vec2 uv=vec2((x-210.)*1.21+1228.,(y-84.)*1.19);
   uv.x+=7.*sin(a);uv.y+=6.*sin(a*2.);
   vec3 castle=texture(night,uv/vec2(1586.,992.)).rgb;
   vec2 c=(uv-vec2(1216.,200.))/1.21;
   float hard=exp(-pow(abs(length(c)-144.)*.06,2.));
   castle+=lilac*(.12+.17*beat)*hard*S(35.,-120.,c.y);
   castle+=lilac*(.51*orbit(c,162.,162.,-a,.0)+.64*orbit(c,201.,57.,a*2.,-.44));
   vec2 n=p*vec2(.008,.026)+vec2(2.*sin(a),.43*cos(a));
   float fog=noise(n)*.7+noise(n*2.6)*.2+noise(n*4.)*.10;
   castle+=vec3(.17,.143,.3)*S(.17,.83,fog)*S(260.,740.,y);
   castle+=vec3(.28,.11,.04)*S(.04,.14,castle.r-castle.b)*(.65+.35*cos(a*4.+.04*x+.02*y));
   col=mix(col,castle*1.04+.15*base,S(0.,2.,d));
   col+=lilac*.54*exp(-abs(d+5.)*1.55);
  }
  float bottom=1180.-.08*x;
  float f=min(y-b-19.,bottom-y);
  if(f>-9.){
   vec2 uv=vec2(.5+(x-210.)/1020.+.02*sin(2.*a),(y-1021.)/348.+.495+.015*cos(2.*a));
   vec3 palm=texture(comic,vec2(uv.x,(838.+clamp(uv.y,0.,1.)*410.)/1254.)).rgb;
   vec2 star=(uv-vec2(.485,.232))*vec2(1020.,348.);
   palm+=vec3(.87,.65,1.)*(.22+beat)*spark(star,84.);
   palm+=vec3(.72,.53,1.)*(.025+.16*beat)*exp(-sq(star)/9900.);
   palm+=lilac*.74*orbit(star,138.,28.,-3.*a,-.22);
   col=mix(col,.89*palm,S(0.,1.5,f));
   col+=lilac*.52*exp(-abs(f+5.)*1.37);
  }
  col+=lilac*spark(p-vec2(210.,1211.),14.);
 }
 float dotInk=.5+.5*sin((x+y)*1.4)*cos((x-y)*1.4);
 col*=.995-.04*dotInk;
 outColor=vec4(mix(base,col,rim),1.);
}
''')
bg['comic']=0;bg['night']=1
quad=glc.vertex_array(bg,[(glc.buffer(np.array([[-1,-1],[3,-1],[-1,3]],'f').tobytes()),'2f','v')])
doll=program('''
in vec2 v;
out vec2 uv;
out float flutter;
uniform float a;
float S(float l,float r,float x){return smoothstep(0.,1.,(x-l)/(r-l));}
mat2 rotate(float ang){return mat2(cos(ang),sin(ang),-sin(ang),cos(ang));}
void main(){
 uv=v;
 vec3 p=vec3(v*vec2(301.,906.)+vec2(49.,332.),0.);
 float x=v.x,y=v.y;
 float breath=sin(3.*a-.7)+.13*sin(6.*a-.2);
 // Project a hinged, swept-back wing from its shoulder.
 float wing=S(.62,.14,x)*S(.084,.178,y)*S(.43-.25*x,.34-.25*x,y);
 vec3 d=vec3(p.xy-vec2(230.,512.),(x-.62)*98.);
 vec3 rest=d;
 float flap=2.*a-1.3*(1.-x);
 d.xz=rotate(.137*cos(flap))*d.xz;d.xy=rotate(.109*sin(flap))*d.xy;
 d.z+=14.*sin(flap+6.*y);p+=(d-rest)*wing;
 float head=S(.179,.088,y)*S(.22,.56,x);
 vec2 neck=vec2(241.,455.);
 p.xy+=head*(rotate(.025*sin(a+.5))*(p.xy-neck)-p.xy+neck);
 float body=S(.67,.19,y);
 p.y+=body*breath*3.35+sin(2.*a)*4.2;
 p.x+=body*2.9*sin(a);
 p.z+=6.*body*breath;
 float freeEdge=S(.33,.61,y)*S(.92,.40,x);
 float phase=3.*a-y*9.+x*2.6+.45*sin(31.*y+10.*x);
 p.z+=freeEdge*19.*cos(phase-.55);
 p.x+=freeEdge*(10.*sin(phase)+4.*sin(5.*a-10.*y));
 p.y+=freeEdge*4.1*cos(phase);
 flutter=.086*wing*sin(flap)+.064*freeEdge*cos(phase);
 float w=1.-p.z/1850.;
 p.xy-=vec2(210.,690.)*(1.-w);
 gl_Position=vec4(p.xy/vec2(420.,630.)-w,0.,w);
}''','''
in vec2 uv;in float flutter;
out vec4 outColor;uniform sampler2D silver;
void main(){
 vec4 c=texture(silver,uv);
 float alpha=1.-.85*smoothstep(.62,1.,uv.y);
 outColor=vec4(c.rgb*(1.+flutter),c.a*alpha*.9);
}''')
doll['silver']=2
x=np.linspace(0,1,112,dtype='f');y=np.linspace(0,1,330,dtype='f')
verts=np.stack(np.meshgrid(x,y),axis=-1);n=len(x)
idx=np.arange(n*len(y),dtype='i').reshape(-1,n)[:-1,:-1].ravel()[:,None]+np.array([0,1,n,n,1,n+1],'i')
hero=glc.vertex_array(doll,[(glc.buffer(verts.tobytes()),'2f','v')],glc.buffer(idx.tobytes()))
particle=program('''
in vec4 rnd;
out float strength;out float bright;
uniform float a;
void main(){
 float u=fract(rnd.x+a/6.2831853);
 float z=.72+rnd.z*.71+.09*cos(a+13.*rnd.w);
 vec3 loc=vec3((rnd.y-.5)*1.8+.23*sin(u*5.+rnd.w*53.),(u-.5)*2.34,z);
 gl_Position=vec4(loc.xy,0.,loc.z);
 gl_PointSize=(8.+21.*pow(rnd.w,4.))/z;
 strength=(.055+.52*pow(.5+.5*sin(4.*a+rnd.y*81.),2.))*smoothstep(.0,.14,u)*smoothstep(.0,.14,1.-u);
 bright=rnd.w;
}''','''
in float strength;in float bright;out vec4 outColor;
void main(){
 vec2 d=gl_PointCoord*2.-1.;
 float g=dot(d,d);
 float l=exp(-g*54.)+.22*exp(-g*4.);
 if(bright>.81)l+=.9*exp(-55.*abs(d.x*d.y)-g*4.);
 outColor=vec4(vec3(.80,.67,1.)*l*strength,1.);
}''')
stars=glc.vertex_array(particle,[(glc.buffer(np.random.default_rng(17).random((203,4),dtype='f').tobytes()),'4f','rnd')])
glc.enable(gl.PROGRAM_POINT_SIZE)
def render(i):
 for u in [bg,doll,particle]:u['a']=math.tau*i/288
 glc.disable(gl.BLEND);quad.render()
 glc.enable(gl.BLEND);glc.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA;hero.render()
 glc.blend_func=gl.ONE,gl.ONE;stars.render(gl.POINTS)
 return fb.read(components=3)
ff=imageio_ffmpeg.get_ffmpeg_exe()
enc=sp.Popen([ff,'-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s','840x1260','-framerate','24','-i','-','-c:v','libx264','-preset','fast','-crf','15','-g','48','-threads','6','-pix_fmt','yuv420p','-movflags','+faststart',str(assets/'comic.mp4')],stdin=sp.PIPE)
for i in range(288):
 b=render(i)
 if i in (0,54,101): Image.frombytes('RGB',(W,H),b).save(base/('检查/panel%d.jpg'%i),quality=95)
 enc.stdin.write(b)
enc.stdin.close();assert enc.wait()==0
# Cached, independent frames for the desktop player. The MP4 remains the portable preview.
sp.run([ff,'-y','-loglevel','error','-i',str(assets/'comic.mp4'),'-pix_fmt','yuvj420p',
        '-c:v','mjpeg','-q:v','2','-threads','4','-f','mjpeg',str(assets/'comic.mjpg')],check=True)
