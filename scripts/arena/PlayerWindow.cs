using System;
using System.Runtime.InteropServices;
using System.Text;
public static class MemeDuelPlayerWindow {
    delegate bool Each(IntPtr window,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Each callback,IntPtr data);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,StringBuilder name,int max);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    public static bool Place(int pid) {
        bool found=false;
        EnumWindows(delegate(IntPtr hwnd,IntPtr data) {
            uint p;GetWindowThreadProcessId(hwnd,out p);
            if(p!=pid)return true;
            var name=new StringBuilder(128);GetClassName(hwnd,name,128);
            if(name.ToString()!="UnityWndClass")return true;
            found=SetWindowPos(hwnd,IntPtr.Zero,-23100,-23100,0,0,0x0001|0x0004|0x0010|0x0040|0x0200);
            return !found;
        },IntPtr.Zero);
        return found;
    }
}