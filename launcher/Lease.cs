using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;

// UPnP IGD: only the default gateway may answer or receive control requests.
sealed class Lease : IAsyncDisposable {
    readonly HttpClient http;
    readonly CancellationTokenSource stop=new();
    readonly string tag="PartyBoard-"+Guid.NewGuid().ToString("N");
    Task renewal=Task.CompletedTask;
    Uri control;
    string service,client;
    int port;
    bool added;
    public Lease(HttpMessageHandler handler=null) {
        http=new HttpClient(handler??new HttpClientHandler{AllowAutoRedirect=false,UseProxy=false,UseCookies=false}){
            Timeout=TimeSpan.FromSeconds(3),MaxResponseContentBufferSize=512*1024};
    }
    internal static Uri Check(Uri uri,IPAddress gateway) {
        if(uri.Scheme!="http" || uri.UserInfo.Length!=0 || uri.Host!=gateway.ToString())
            throw new InvalidDataException("adresse de contrôle hors passerelle");
        return uri;
    }
    static async Task<(IPAddress local,IPAddress gateway,Uri location)> Discover(CancellationToken token){
        var routes=(from n in NetworkInterface.GetAllNetworkInterfaces()
                    where n.OperationalStatus==OperationalStatus.Up && n.NetworkInterfaceType!=NetworkInterfaceType.Loopback
                    let props=n.GetIPProperties()
                    from g in props.GatewayAddresses
                    where g.Address.AddressFamily==AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)
                    from a in props.UnicastAddresses
                    where a.Address.AddressFamily==AddressFamily.InterNetwork
                    select (a.Address,g.Address)).Distinct().ToArray();
        if(routes.Length!=1) throw new InvalidOperationException("passerelle IPv4 non unique");
        var (local,gateway)=routes[0];
        using var udp=new UdpClient(new IPEndPoint(local,0));
        udp.Client.SetSocketOption(SocketOptionLevel.IP,SocketOptionName.MulticastTimeToLive,1);
        var target=new IPEndPoint(IPAddress.Parse("239.255.255.250"),1900);
        var request=Encoding.ASCII.GetBytes("M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 2\r\nST: urn:schemas-upnp-org:device:InternetGatewayDevice:1\r\n\r\n");
        await udp.SendAsync(request,target,token);
        await udp.SendAsync(request,target,token);
        while(true){
            var reply=await udp.ReceiveAsync(token);
            if(!reply.RemoteEndPoint.Address.Equals(gateway)) continue;
            foreach(var line in Encoding.ASCII.GetString(reply.Buffer).Split('\n'))
                if(line.StartsWith("LOCATION:",StringComparison.OrdinalIgnoreCase) &&
                   Uri.TryCreate(line[9..].Trim(),UriKind.Absolute,out var uri))
                    return (local,gateway,Check(uri,gateway));
        }
    }
    static string Value(XContainer x,string name)=>x.Descendants().FirstOrDefault(e=>e.Name.LocalName==name)?.Value.Trim();
    static bool Supported(string s)=>s is "urn:schemas-upnp-org:service:WANIPConnection:1"
        or "urn:schemas-upnp-org:service:WANIPConnection:2" or "urn:schemas-upnp-org:service:WANPPPConnection:1";
    internal async Task<string> Map(IPAddress local,IPAddress gateway,Uri location,int number,CancellationToken token){
        client=local.ToString();
        port=number;
        var doc=XDocument.Parse(await http.GetStringAsync(Check(location,gateway),token));
        var entry=doc.Descendants().FirstOrDefault(e=>e.Name.LocalName=="service" && Supported(Value(e,"serviceType")))
            ??throw new InvalidDataException("service de redirection absent");
        service=Value(entry,"serviceType");
        var root=Value(doc,"URLBase");
        control=Check(new Uri(string.IsNullOrEmpty(root)?location:new Uri(root),Value(entry,"controlURL")),gateway);
        var external=Value(await Call("GetExternalIPAddress",token),"NewExternalIPAddress");
        if(!IPAddress.TryParse(external,out var ip) || ip.AddressFamily!=AddressFamily.InterNetwork)
            throw new InvalidDataException("IPv4 externe invalide");
        var b=ip.GetAddressBytes();
        if(b[0] is 0 or 10 or 127 or >=224 || b[0]==192 && b[1]==168 || b[0]==172 && b[1]>=16 && b[1]<=31 ||
           b[0]==100 && b[1]>=64 && b[1]<=127 || b[0]==169 && b[1]==254)
            throw new InvalidDataException("IPv4 de la box non publique (double NAT possible)");
        if(await Call("GetSpecificPortMappingEntry",token)!=null) throw new InvalidOperationException("port UDP déjà réservé");
        await Call("AddPortMapping",token);
        added=true;
        return ip.ToString();
    }
    async Task<XDocument> Call(string action,CancellationToken token){
        XNamespace soap="http://schemas.xmlsoap.org/soap/envelope/";
        var body=new XElement(XName.Get(action,service),new XAttribute(XNamespace.Xmlns+"u",service));
        if(action!="GetExternalIPAddress") body.Add(new XElement("NewRemoteHost",""),new XElement("NewExternalPort",port),new XElement("NewProtocol","UDP"));
        if(action=="AddPortMapping") body.Add(new XElement("NewInternalPort",port),new XElement("NewInternalClient",client),
            new XElement("NewEnabled",1),new XElement("NewPortMappingDescription",tag),new XElement("NewLeaseDuration",600));
        var xml=new XElement(soap+"Envelope",new XAttribute(XNamespace.Xmlns+"s",soap),
            new XAttribute(soap+"encodingStyle","http://schemas.xmlsoap.org/soap/encoding/"),new XElement(soap+"Body",body));
        using var req=new HttpRequestMessage(HttpMethod.Post,control);
        req.Headers.Add("SOAPAction","\""+service+"#"+action+"\"");
        req.Content=new StringContent(xml.ToString(SaveOptions.DisableFormatting),Encoding.UTF8,"text/xml");
        using var res=await http.SendAsync(req,token);
        var doc=XDocument.Parse(await res.Content.ReadAsStringAsync(token));
        var error=Value(doc,"errorCode");
        if(error=="714" && action=="GetSpecificPortMappingEntry") return null;
        if(error!=null) throw new InvalidOperationException(error=="725"?"la box exige une règle permanente":"refus de la box "+error);
        res.EnsureSuccessStatusCode();
        if(!doc.Descendants().Any(e=>e.Name.LocalName==action+"Response")) throw new InvalidDataException("réponse UPnP inattendue");
        return doc;
    }
    async Task<bool> Owned(CancellationToken token){
        var e=await Call("GetSpecificPortMappingEntry",token);
        return e!=null && Value(e,"NewPortMappingDescription")==tag && Value(e,"NewInternalClient")==client && Value(e,"NewInternalPort")==port.ToString();
    }
    public async Task<string> Open(int number,string fallback,Action<string> report,CancellationToken token,Action warning=null){
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(8));
        try{
            report("UPnP · recherche de la box…");
            using var search=CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
            search.CancelAfter(TimeSpan.FromSeconds(3));
            var (local,gateway,url)=await Discover(search.Token);
            string address=await Map(local,gateway,url,number,deadline.Token);
            token.ThrowIfCancellationRequested();
            renewal=Renew(warning??(()=>report("UPnP · renouvellement impossible, la redirection risque d’expirer.")));
            if(warning==null)report($"UPnP · redirection temporaire UDP {number} acceptée par la box");
            return address;
        }catch(Exception e){
            token.ThrowIfCancellationRequested();
            string reason=e is OperationCanceledException?"délai dépassé":e.Message;
            if(warning!=null)warning();
            else report($"UPnP indisponible ({reason}). Mode manuel sur {fallback}. Pour Internet, vérifiez l’IPv4 publique et redirigez UDP {number} vers ce PC.");
            return fallback;
        }
    }
    async Task Renew(Action warning){
        try{
            while(true){
                await Task.Delay(TimeSpan.FromMinutes(5),stop.Token);
                if(!await Owned(stop.Token)) throw new InvalidOperationException();
                await Call("AddPortMapping",stop.Token);
            }
        } catch(OperationCanceledException) when(stop.IsCancellationRequested){}
          catch(Exception){warning();}
    }
    public async ValueTask DisposeAsync(){
        stop.Cancel();
        await renewal;
        if(added) try{
            using var end=new CancellationTokenSource(TimeSpan.FromSeconds(3));
            if(await Owned(end.Token)) await Call("DeletePortMapping",end.Token);
        }catch(Exception){ /* The requested lease expires without renewal. */ }
        http.Dispose();
        stop.Dispose();
    }
}
