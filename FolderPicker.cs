using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SeasonFolders
{
    // Explorer's own "Select Folder" window (IFileOpenDialog set to pick folders): address bar, quick access, search, New folder.
    // .NET Framework's FolderBrowserDialog is the old tree view, so it is only the fallback if this fails.
    static class FolderPicker
    {
        const uint FOS_PICKFOLDERS = 0x20, FOS_FORCEFILESYSTEM = 0x40, FOS_PATHMUSTEXIST = 0x800;
        const int ERROR_CANCELLED = unchecked((int)0x800704C7);
        const uint SIGDN_FILESYSPATH = 0x80058000;

        // returns the chosen folder, or null if the user cancelled
        public static string Pick(IWin32Window owner, string title, string start)
        {
            try { return PickModern(owner == null ? IntPtr.Zero : owner.Handle, title, start); }
            catch { }
            using (var d = new FolderBrowserDialog { Description = title })
            {
                if (Directory.Exists(start)) d.SelectedPath = start;
                return d.ShowDialog(owner) == DialogResult.OK && Directory.Exists(d.SelectedPath) ? d.SelectedPath : null;
            }
        }

        static string PickModern(IntPtr owner, string title, string start)
        {
            var d = (IFileDialog)new FileOpenDialogCom();
            try
            {
                uint o;
                d.GetOptions(out o);
                d.SetOptions(o | FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM | FOS_PATHMUSTEXIST);
                if (!string.IsNullOrEmpty(title)) d.SetTitle(title);
                if (Directory.Exists(start))
                {
                    Guid iid = typeof(IShellItem).GUID;
                    IShellItem at;
                    if (SHCreateItemFromParsingName(start, IntPtr.Zero, ref iid, out at) == 0 && at != null)
                    {
                        try { d.SetFolder(at); }
                        finally { Marshal.ReleaseComObject(at); }
                    }
                }
                int hr = d.Show(owner);
                if (hr == ERROR_CANCELLED) return null;
                Marshal.ThrowExceptionForHR(hr);
                IShellItem item;
                d.GetResult(out item);
                if (item == null) return null;
                try
                {
                    IntPtr p;
                    item.GetDisplayName(SIGDN_FILESYSPATH, out p);
                    try { return Marshal.PtrToStringUni(p); }
                    finally { Marshal.FreeCoTaskMem(p); }
                }
                finally { Marshal.ReleaseComObject(item); }
            }
            finally { Marshal.ReleaseComObject(d); }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        static extern int SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, out IShellItem item);

        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        class FileOpenDialogCom { }

        // vtable order matters: only the methods up to GetResult are declared, in Windows' order
        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint count, IntPtr specs);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint fos);
            void GetOptions(out uint fos);
            void SetDefaultFolder(IShellItem item);
            void SetFolder(IShellItem item);
            void GetFolder(out IShellItem item);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem item);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint sigdn, out IntPtr name);
            void GetAttributes(uint mask, out uint attribs);
            void Compare(IShellItem other, uint hint, out int order);
        }
    }
}
