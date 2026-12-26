using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Globalization;
namespace Loupedeck.LightCraftCTPlugin;

internal sealed class Bridge(int port) : IDisposable
{
    TcpClient? client;
    StreamReader? reader;
    int serial;
    public void Dispose() { client?.Dispose(); client=null; reader?.Dispose(); reader=null; }
    JsonElement Call(string method, object parameters)
    {
        if(client==null) {
            client=new TcpClient { NoDelay=true, ReceiveTimeout=2400, SendTimeout=800 };
            client.Connect("127.0.0.1",port);
            reader=new(client.GetStream(), Encoding.UTF8);
        }
        var id=++serial;
        var line=JsonSerializer.Serialize(new {id,method,@params=parameters});
        client.GetStream().Write(Encoding.UTF8.GetBytes(line+"\n"));
        using var doc=JsonDocument.Parse(reader!.ReadLine()??throw new IOException("Disconnected"));
        var obj=doc.RootElement;
        if(!obj.GetProperty("ok").GetBoolean() || obj.GetProperty("id").GetInt32()!=id)
            throw new IOException("LightCraft rejected "+method);
        return obj.GetProperty("result").Clone();
    }
    JsonElement Exec(string command, object? args=null) =>
        Call("engine.execute",new {command,@params=args??new {}});
    public long Active() => Exec("library.state").GetProperty("selection").GetProperty("active").GetInt64();
    public double? ReadZoom() {
        var state=Call("ui.inspect",new {});
        if(!state.TryGetProperty("ui",out var ui) || !ui.TryGetProperty("zoom",out var z))return null;
        if(z.ValueKind==JsonValueKind.String && z.GetString()=="fit")return 0;
        if(z.ValueKind==JsonValueKind.Object && z.TryGetProperty("percent",out var pct)
           && pct.TryGetDouble(out var value) && value>0)return value;
        return null;
    }
    public Dictionary<string,string> Values() {
        var result=new Dictionary<string,string>();
        foreach(var c in Exec("develop.controls").EnumerateArray()) {
            var id=c.GetProperty("id").GetString()!;
            if(!Controls.Labels.ContainsKey(id)) continue;
            var value=c.GetProperty("value").GetDouble();
            result[id]=value.ToString(id=="light.exposure"?"0.00":"0",CultureInfo.InvariantCulture);
        }
        return result;
    }
    void Key(string key,bool ctrl=false) => Call("ui.key",new {key,ctrl,cmd=ctrl});
    public void Send(string action,int count=0,long? expected=null) {
        if(action=="zoom") {
            for(int i=0;i<Math.Min(8,Math.Abs(count));i++) Key(count>0?"Equals":"Minus",true);
            return;
        }
        if(Controls.Labels.ContainsKey(action)){
            if(count==0) Exec("develop.resetControl",new {control=action});
            else Exec("develop.adjust",new {control=action,delta=count*(action=="wb.temp"?50:action=="light.exposure"?0.01:1)});
            return;
        }
        switch(action) {
            case "reset": if(expected.HasValue && Active()==expected.Value) Exec("develop.reset",new {ids=new[]{expected.Value}}); break;
            case "grid": Call("ui.set",new {view="squareGrid"}); break;
            case "edit": Call("ui.set",new {view="detail",right="edit"}); break;
            case "fit": Key("0",true); break;
            case "compare": Key("Y"); break;
            case "original": Key("Backslash"); break;
            case "crop": Key("R"); break;
            case "wb": Exec("develop.wb",new {mode="auto"});break;
            case "prev": Exec("library.previous");break;
            case "next": Exec("library.next");break;
            case "undo": case "redo": Exec("edit."+action);break;
            case "auto": case "copy": case "paste": Exec("develop."+action);break;
            case "pick": case "reject": case "unflag": Exec("photo."+action,new {ids=new[]{Active()},advance=false});break;
            default:
                if(action.Length==1 && action[0] is >= '0' and <= '5')
                    Exec("photo.rate",new {rating=action[0]-'0',ids=new[]{Active()},advance=false});
                break;
        }
    }
}
internal static class Controls {
    internal static readonly Dictionary<string,string> Labels=new(){
        ["light.exposure"]="Exposure",["light.highlights"]="Highlights",["light.whites"]="Whites",
        ["light.contrast"]="Contrast",["light.shadows"]="Shadows",["light.blacks"]="Blacks",
        ["wb.temp"]="Temp",["curve.highlights"]="C. High",["curve.lights"]="Lights",
        ["wb.tint"]="Tint",["curve.shadows"]="C. Shadow",["curve.darks"]="Darks"};
}
