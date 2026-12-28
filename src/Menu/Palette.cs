using UnityEngine;
internal static class Palette {
    internal static readonly string[] Names={"青色","天蓝","靛蓝","紫色","粉色","红色","橙色","金黄","翠绿","白色"};
    internal static readonly uint[] Rgb={0x05FFFF,0x45B7FF,0x627CFF,0xC471FF,0xFF72BB,0xFF4141,0xFF8B33,0xFFE632,0x50FF89,0xFFFFFF};
    internal static int Index(int n)=>n>=0&&n<Rgb.Length?n:0;
    internal static int Next(int n,int delta)=>(Index(n)+delta+Rgb.Length)%Rgb.Length;
    internal static Color Tint(int n){
        uint c=Rgb[Index(n)];
        return new Color((c>>16)/255f,((c>>8)&255)/255f,(c&255)/255f,1f);
    }
    internal static uint Arrow(uint original,int n){
        int i=Index(n);
        if(i==0||original!=0x49ffffffu&&original!=0x00efffffu)return original;
        uint c=Rgb[i];
        if(original==0x49ffffffu)c=(((c&0xfcfcfc)>>2)*3)+0x414141;
        return (c<<8)|255u;
    }
}
