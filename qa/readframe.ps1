param([string]$name)
Add-Type -TypeDefinition @"
using System.IO;
public static class ReadFrame {
public static void Decode(string path){
 var src=File.ReadAllBytes(path);
 using(var w=new BinaryWriter(File.Create(path+".bmp"))){
 w.Write((ushort)19778);w.Write(54+640*480*3);w.Write(0);w.Write(54);
 w.Write(40);w.Write(640);w.Write(-480);w.Write((ushort)1);w.Write((ushort)24);
 for(int i=0;i<6;i++) w.Write(0);
 for(int y=0;y<480;y++)for(int x=0;x<640;x++){
 int p=2*((y/4*160+x/4)*16+(y%4)*4+x%4);
 int c=src[p]*256+src[p+1];w.Write((byte)((c&31)*255/31));w.Write((byte)(((c>>5)&63)*255/63));w.Write((byte)((c>>11)*255/31));
 }
 }
}
}
"@
Get-ChildItem "tests/online-$name/0/*.rgb565" | ForEach-Object {[ReadFrame]::Decode($_.FullName)}
