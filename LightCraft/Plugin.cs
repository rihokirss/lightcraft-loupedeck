using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Diagnostics;
namespace Loupedeck.LightCraftCTPlugin;

public sealed class LightCraftCTApplication : ClientApplication {
    protected override string GetProcessName() => "";
    protected override string GetBundleName() => "";
}
public sealed class LightCraftCTPlugin : Plugin {
    public override bool HasNoApplication=>true;
    public override bool UsesApplicationApiOnly=>true;
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("iphlpapi.dll")]
    static extern uint GetExtendedTcpTable(IntPtr buffer,ref int length,bool sort,int family,int kind,uint reserved);
    // Only the foreground LightCraft instance may receive edits, even if a second window is open.
    static bool OwnsPort(uint pid){
        int len=0;
        GetExtendedTcpTable(IntPtr.Zero,ref len,false,2,3,0);
        if(len<=0)return false;
        var ptr=Marshal.AllocHGlobal(len);
        try{
            if(GetExtendedTcpTable(ptr,ref len,false,2,3,0)!=0)return false;
            for(int i=0;i<Marshal.ReadInt32(ptr);i++){
                var row=ptr+4+24*i;
                if(Marshal.ReadInt32(row,20)==pid && Marshal.ReadInt32(row,4)==0x0100007f &&
                    Marshal.ReadByte(row,8)*256+Marshal.ReadByte(row,9)==49781)return true;
            }
            return false;
        }finally{Marshal.FreeHGlobal(ptr);}
    }
    static bool Focused(){
        try{
            GetWindowThreadProcessId(GetForegroundWindow(),out var pid);
            using var p=Process.GetProcessById((int)pid);
            return p.ProcessName.Equals("lightcraft",StringComparison.OrdinalIgnoreCase) && OwnsPort(pid);
        }catch{return false;}
    }
    readonly CancellationTokenSource stop=new();
    readonly ConcurrentQueue<(string Key,int Diff,long Time)> queue=new();
    volatile Dictionary<string,string> values=new();
    internal event Action<string>? Changed;
    internal event Action? ZoomChanged;
    double zoom=-1;
    internal double? Zoom => Volatile.Read(ref zoom) is var z && z>=0 ? z : null;
    void SetZoom(double? percent){
        var next=percent??-1;
        if(Interlocked.Exchange(ref zoom,next)!=next) ZoomChanged?.Invoke();
    }
    internal string Value(string key)=>values.GetValueOrDefault(key,"Offline");
    public override void Load(){Log.Info("LightCraft CT loaded");Task.Run(Worker);}
    public override void Unload(){stop.Cancel();}
    internal void Post(string key,int diff=0){
        if(Focused() && queue.Count<80) queue.Enqueue((key,diff,Environment.TickCount64));
    }
    void Publish(Dictionary<string,string> current){
        var old=values;values=current;
        foreach(var key in Controls.Labels.Keys)
            if(old.GetValueOrDefault(key)!=current.GetValueOrDefault(key)) Changed?.Invoke(key);
    }
    async Task Worker(){
        using var app=new Bridge(49781);
        long poll=0;long? armed=null;bool online=false;
        while(!stop.IsCancellationRequested){
            try{
                if(!Focused()){
                    armed=null;queue.Clear();app.Dispose();poll=0;SetZoom(null);if(online){online=false;Publish(new());}
                    await Task.Delay(180); continue;
                }
                if(queue.TryDequeue(out var item)){
                    if(Environment.TickCount64-item.Time>700) continue;
                    int count=item.Diff;
                    if(count!=0) {
                        while(queue.TryPeek(out var next)&&next.Key==item.Key&&next.Diff!=0&&Math.Sign(next.Diff)==Math.Sign(count)){
                            if(queue.TryDequeue(out var more)) count+=more.Diff;
                        }
                    }
                    if(item.Key=="arm") armed=app.Active();
                    else if(item.Key=="reset"){var photo=armed;armed=null;app.Send("reset",0,photo);}
                    else {armed=null;app.Send(item.Key,count);}
                    poll=0;
                }else if(Environment.TickCount64>=poll){
                    SetZoom(app.ReadZoom());
                    Publish(app.Values());poll=Environment.TickCount64+750;
                    if(!online) Log.Info("LightCraft connected");
                    online=true;
                }else await Task.Delay(18);
            }catch(Exception e){
                if(online) Log.Error("LightCraft: "+e.Message);
                online=false;armed=null;queue.Clear();app.Dispose();SetZoom(null);Publish(new());await Task.Delay(550);
            }
        }
    }
}
public sealed class EditDial:PluginDynamicAdjustment {
    public EditDial():base(true){
        foreach(var p in Controls.Labels) AddParameter(p.Key,p.Value,"LightCraft");
        AddParameter("zoom","Zoom","LightCraft");
    }
    LightCraftCTPlugin Host=>(LightCraftCTPlugin)Plugin;
    protected override bool OnLoad(){Host.Changed+=Refresh;return true;}
    protected override bool OnUnload(){Host.Changed-=Refresh;return true;}
    void Refresh(string p)=>AdjustmentValueChanged(p);
    protected override string GetAdjustmentDisplayName(string p,PluginImageSize size)=>Controls.Labels.GetValueOrDefault(p,"Zoom");
    protected override string GetAdjustmentValue(string p)=>p=="zoom"?(Host.Zoom switch {null=>"Offline",0=>"Fit",var n=>$"{n:0.#}%"}):Host.Value(p);
    protected override void ApplyAdjustment(string p,int diff){if(diff!=0) Host.Post(p,diff);}
    protected override void RunCommand(string p)=>Host.Post(p=="zoom"?"fit":p);
}
public sealed class PhotoKey:PluginDynamicCommand {
    static readonly string[] keys="undo redo compare original crop auto copy paste wb pick reject reset fit grid edit next prev unflag 0 1 2 3 4 5".Split();
    public PhotoKey(){foreach(var k in keys)AddParameter(k,k,"LightCraft");}
    protected override BitmapImage GetCommandImage(string p,PluginImageSize size){
        using var stream=GetType().Assembly.GetManifestResourceStream("LightCraftCT.icons."+p+".png");
        if(stream==null)return base.GetCommandImage(p,size);
        using var buf=new MemoryStream();stream.CopyTo(buf);return BitmapImage.FromArray(buf.ToArray());
    }
    LightCraftCTPlugin Host=>(LightCraftCTPlugin)Plugin;
    long pressed;
    protected override bool ProcessButtonEvent2(string p,DeviceButtonEvent2 ev){
        if(p!="reset") return base.ProcessButtonEvent2(p,ev);
        if(ev.EventType==DeviceButtonEventType.Press){pressed=Environment.TickCount64;Host.Post("arm");}
        if(ev.EventType==DeviceButtonEventType.Release){
            long start=Interlocked.Exchange(ref pressed,0);
            if(start!=0 && (ev.PressDuration>=1000 || Environment.TickCount64-start>=1000)) Host.Post("reset");
        }
        return true;
    }
    protected override void RunCommand(string p){if(p!="reset") Host.Post(p);}
}


