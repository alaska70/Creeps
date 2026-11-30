#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#define UNICODE
#define _UNICODE
#include <windows.h>
#include <shlobj.h>

#include <mmsystem.h>
#include <algorithm>
#include <array>
#include <string>
#include <vector>
#include <cstring>
#include <cstdio>
#include "sciter-x.h"
#define STBI_ONLY_ZLIB
#define STBI_SUPPORT_ZLIB
#define STB_IMAGE_IMPLEMENTATION
#include "stb_image.h"
#include "package.h"
#include "screen.h"
static GameScreen gameScreen;

extern "C" const unsigned char payload[];
using EngineCall=const char*(*)(const char*);
static EngineCall engine;
static std::wstring directory,preferences;
static std::wstring wide(const std::string& s){
 int n=MultiByteToWideChar(CP_UTF8,0,s.data(),int(s.size()),nullptr,0);
 std::wstring v(n,0);if(n)MultiByteToWideChar(CP_UTF8,0,s.data(),int(s.size()),v.data(),n);return v;
}
static std::string encodedUtf8(const wchar_t* s,int n){
 int bytes=WideCharToMultiByte(CP_UTF8,0,s,n,nullptr,0,nullptr,nullptr);
 std::string v(bytes,0);if(bytes)WideCharToMultiByte(CP_UTF8,0,s,n,v.data(),bytes,nullptr,nullptr);return v;
}
static bool writePayload(){
 wchar_t base[MAX_PATH];if(FAILED(SHGetFolderPathW(nullptr,CSIDL_LOCAL_APPDATA|CSIDL_FLAG_CREATE,nullptr,0,base)))return false;
 std::wstring root=std::wstring(base)+L"\\Creeps";CreateDirectoryW(root.c_str(),nullptr);
 preferences=root+L"\\settings.ini";directory=root+L"\\"+BUILD_ID;CreateDirectoryW(directory.c_str(),nullptr);
 std::vector<char> raw(CONTENT_BYTES);
 if(stbi_zlib_decode_buffer(raw.data(),raw.size(),(const char*)payload,PACKAGE_BYTES)!=CONTENT_BYTES)return false;
 size_t pos=0;
 while(pos<raw.size()){
  if(raw.size()-pos<8)return false;unsigned nameBytes,fileBytes;
  memcpy(&nameBytes,raw.data()+pos,4);memcpy(&fileBytes,raw.data()+pos+4,4);pos+=8;
  if(nameBytes>128||size_t(nameBytes)+fileBytes>raw.size()-pos)return false;
  const std::string name(raw.data()+pos,nameBytes);pos+=nameBytes;
  if(gameScreen.add(name,raw.data()+pos,fileBytes)){pos+=fileBytes;continue;}
  auto file=directory+L"\\"+wide(name);
  // Verify cached contents before loading executable code. Publish replacements atomically.
  HANDLE old=CreateFileW(file.c_str(),GENERIC_READ,FILE_SHARE_READ|FILE_SHARE_DELETE,nullptr,OPEN_EXISTING,0,nullptr);
  bool same=false;
  if(old!=INVALID_HANDLE_VALUE){if(GetFileSize(old,nullptr)==fileBytes){std::vector<char> existing(fileBytes);DWORD n=0;same=ReadFile(old,existing.data(),fileBytes,&n,nullptr)&&n==fileBytes&&!memcmp(existing.data(),raw.data()+pos,n);}CloseHandle(old);}
  if(!same){
   auto tmp=file+L"."+std::to_wstring(GetCurrentProcessId())+L".tmp";
   HANDLE h=CreateFileW(tmp.c_str(),GENERIC_WRITE,0,nullptr,CREATE_ALWAYS,FILE_ATTRIBUTE_NORMAL,nullptr);if(h==INVALID_HANDLE_VALUE)return false;
   DWORD n=0;bool ok=WriteFile(h,raw.data()+pos,fileBytes,&n,nullptr)&&n==fileBytes;CloseHandle(h);
   if(!ok||!MoveFileExW(tmp.c_str(),file.c_str(),MOVEFILE_REPLACE_EXISTING|MOVEFILE_WRITE_THROUGH)){DeleteFileW(tmp.c_str());return false;}
  }pos+=fileBytes;
 }return true;
}
static std::array<std::vector<short>,10> clips;
static std::array<std::vector<size_t>,9> voices;
static size_t musicPos;
static bool musicOn, effectsOn=true;
static CRITICAL_SECTION mixLock;
static HANDLE stopped,worker;
static DWORD WINAPI mix(LPVOID){
 HANDLE ready=CreateEventW(nullptr,FALSE,FALSE,nullptr);HWAVEOUT out=nullptr;
 WAVEFORMATEX fmt={WAVE_FORMAT_PCM,1,44100,88200,2,16,0};
 if(!ready||waveOutOpen(&out,WAVE_MAPPER,&fmt,(DWORD_PTR)ready,0,CALLBACK_EVENT)!=MMSYSERR_NOERROR){if(ready)CloseHandle(ready);return 0;}
 std::array<std::array<short,1024>,4> pcm{};std::array<WAVEHDR,4> blocks{};
 for(int i=0;i<4;i++){blocks[i].lpData=(LPSTR)pcm[i].data();blocks[i].dwBufferLength=sizeof(pcm[i]);waveOutPrepareHeader(out,&blocks[i],sizeof(WAVEHDR));}
 HANDLE events[]={stopped,ready};
 while(WaitForSingleObject(stopped,0)!=WAIT_OBJECT_0){
  for(int i=0;i<4;i++){auto &b=blocks[i];if(b.dwFlags&WHDR_INQUEUE)continue;
   EnterCriticalSection(&mixLock);for(auto &sample:pcm[i]){
    int v=0;if(musicOn&&!clips[9].empty()){v=clips[9][musicPos++];if(musicPos==clips[9].size())musicPos=0;}
    for(int k=0;k<9;k++)for(auto &p:voices[k])if(p<clips[k].size())v+=clips[k][p++];
    sample=(short)std::clamp(v,-32768,32767);
   }for(int k=0;k<9;k++){auto &list=voices[k];list.erase(std::remove_if(list.begin(),list.end(),[k](size_t p){return p>=clips[k].size();}),list.end());}
   LeaveCriticalSection(&mixLock);waveOutWrite(out,&b,sizeof(b));
  }WaitForMultipleObjects(2,events,FALSE,100);
 }
 waveOutReset(out);for(auto &b:blocks)waveOutUnprepareHeader(out,&b,sizeof(b));waveOutClose(out);CloseHandle(ready);return 0;
}
static void initAudio(){
 InitializeCriticalSection(&mixLock);stopped=CreateEventW(nullptr,TRUE,FALSE,nullptr);
 for(int k=0;k<10;k++){if(k==2)continue;auto stem=k==8?L"defeat":k==9?L"music":std::to_wstring(k);FILE* f=_wfopen((directory+L"\\"+stem+L".wav").c_str(),L"rb");if(!f)continue;
  fseek(f,0,SEEK_END);long n=ftell(f);if(n>44){fseek(f,44,SEEK_SET);clips[k].resize((n-44)/2);fread(clips[k].data(),2,clips[k].size(),f);}fclose(f);
 }worker=CreateThread(nullptr,0,mix,nullptr,0,nullptr);
}
static void invoke(void* tag,UINT argc,const VALUE* args,VALUE* out){
 LPCWSTR text=nullptr;UINT len=0;if(argc!=1||ValueStringData(args,&text,&len)!=0)return;
 auto input=encodedUtf8(text,len);std::wstring answer;
 if(!tag){const char* json=engine(input.c_str());if(json)answer=wide(json);}
 else if(input=="read-music"||input=="read-effects"){
  wchar_t pref[8];GetPrivateProfileStringW(L"Audio",wide(input.substr(5)).c_str(),L"on",pref,8,preferences.c_str());answer=pref;
 }else if(input.rfind("save-",0)==0){
  auto cut=input.rfind('-');if(cut>5)WritePrivateProfileStringW(L"Audio",wide(input.substr(5,cut-5)).c_str(),wide(input.substr(cut+1)).c_str(),preferences.c_str());
 }else{
  EnterCriticalSection(&mixLock);if(input=="music-on"||input=="music-off")musicOn=input=="music-on";
  else if(input=="effects-on"||input=="effects-off"){
   effectsOn=input=="effects-on";
   if(!effectsOn)for(auto &list:voices)list.clear();
  }else if(effectsOn){int k=input=="defeat"?8:input.size()==1?int(input[0]-'0'):-1;if(k>=0&&k<9&&voices[k].size()<16)voices[k].push_back(0);}
  LeaveCriticalSection(&mixLock);
 }ValueStringDataSet(out,answer.data(),answer.size(),0);
}
static void release(void*){}
static void bind(HWINDOW w,const char* name,void* tag){VALUE v{};ValueNativeFunctorSet(&v,invoke,release,tag);SciterSetVariable(w,name,&v);ValueClear(&v);}
static int fail(const wchar_t* msg){MessageBoxW(nullptr,msg,L"Creeps",MB_OK|MB_ICONERROR);return 1;}
int WINAPI WinMain(HINSTANCE,HINSTANCE,LPSTR,int){
 SetProcessDPIAware();SetDefaultDllDirectories(LOAD_LIBRARY_SEARCH_SYSTEM32|LOAD_LIBRARY_SEARCH_USER_DIRS);
 if(!writePayload())return fail(L"Creeps could not unpack its game files into your local app data.");
 HMODULE ui=LoadLibraryExW((directory+L"\\sciter.dll").c_str(),nullptr,LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR|LOAD_LIBRARY_SEARCH_SYSTEM32);
 HMODULE core=LoadLibraryExW((directory+L"\\engine.dll").c_str(),nullptr,LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR|LOAD_LIBRARY_SEARCH_SYSTEM32);
 if(!ui||!core)return fail(L"The bundled game engine could not start.");
 auto api=(SciterAPI_ptr)GetProcAddress(ui,"SciterAPI");engine=(EngineCall)GetProcAddress(core,"CreepsCall");if(!engine||!api)return fail(L"The bundled game engine is incomplete.");
 _SAPI(api());OleInitialize(nullptr);initAudio();RECT frame={36,36,std::min(1476,GetSystemMetrics(SM_CXSCREEN)-24),std::min(936,GetSystemMetrics(SM_CYSCREEN)-54)};
 auto w=SciterCreateWindow(SW_MAIN|SW_TITLEBAR|SW_RESIZEABLE|SW_CONTROLS,&frame,nullptr,nullptr,nullptr);if(!w)return fail(L"Creeps could not open its game window.");
 if(!gameScreen.open(w))return fail(L"The bundled game screen could not be initialized.");
 bind(w,"nativeCall",nullptr);bind(w,"nativeMedia",(void*)1);sciter::value result;
 if(!SciterEval(w,L"bootNative()",12,&result))return fail(L"Creeps could not initialize its controls.");
 SetWindowTextW(w,L"Creeps - Build 14");ShowWindow(w,SW_SHOW);UpdateWindow(w);MSG msg;
 while(GetMessageW(&msg,nullptr,0,0)>0){TranslateMessage(&msg);DispatchMessageW(&msg);}
 SetEvent(stopped);if(worker){WaitForSingleObject(worker,INFINITE);CloseHandle(worker);}CloseHandle(stopped);DeleteCriticalSection(&mixLock);return 0;
}
