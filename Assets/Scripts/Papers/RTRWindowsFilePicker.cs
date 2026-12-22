using System;
using System.Runtime.InteropServices;

public static class RTRWindowsFilePicker
{
    private const int FileMustExist = 0x00001000;
    private const int PathMustExist = 0x00000800;
    private const int NoChangeDirectory = 0x00000008;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OpenFileName
    {
        public int structSize;
        public IntPtr owner;
        public IntPtr instance;
        public IntPtr filter;
        public IntPtr customFilter;
        public int maxCustomFilter;
        public int filterIndex;
        public IntPtr file;
        public int maxFile;
        public IntPtr fileTitle;
        public int maxFileTitle;
        public IntPtr initialDirectory;
        public IntPtr title;
        public int flags;
        public short fileOffset;
        public short fileExtension;
        public IntPtr defaultExtension;
        public IntPtr customData;
        public IntPtr hook;
        public IntPtr templateName;
        public IntPtr reservedPointer;
        public int reserved;
        public int flagsEx;
    }

    [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW",
        CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetOpenFileName(ref OpenFileName openFileName);

    public static bool TryPickImage(out string path)
    {
        return TryPick(
            "Select a map image",
            "Image files\0*.png;*.jpg;*.jpeg\0PNG image\0*.png\0JPEG image\0*.jpg;*.jpeg\0All files\0*.*\0\0",
            out path);
    }

    public static bool TryPickAudio(out string path)
    {
        return TryPick(
            "Select audio",
            "Audio files\0*.wav;*.mp3;*.ogg;*.aif;*.aiff\0" +
            "WAV audio\0*.wav\0MP3 audio\0*.mp3\0Ogg audio\0*.ogg\0" +
            "AIFF audio\0*.aif;*.aiff\0All files\0*.*\0\0",
            out path);
    }

    private static bool TryPick(string title, string filter, out string path)
    {
        path = null;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        IntPtr filterPointer = IntPtr.Zero;
        IntPtr filePointer = IntPtr.Zero;
        IntPtr fileTitlePointer = IntPtr.Zero;
        IntPtr titlePointer = IntPtr.Zero;
        try
        {
            const int maxPathCharacters = 32768;
            const int maxFileTitleCharacters = 1024;
            filterPointer = Marshal.StringToHGlobalUni(filter);
            filePointer = Marshal.AllocHGlobal(maxPathCharacters * sizeof(char));
            fileTitlePointer = Marshal.AllocHGlobal(maxFileTitleCharacters * sizeof(char));
            titlePointer = Marshal.StringToHGlobalUni(title);
            ZeroBuffer(filePointer, maxPathCharacters);
            ZeroBuffer(fileTitlePointer, maxFileTitleCharacters);

            OpenFileName dialog = new OpenFileName
            {
                structSize = Marshal.SizeOf(typeof(OpenFileName)),
                filter = filterPointer,
                filterIndex = 1,
                file = filePointer,
                maxFile = maxPathCharacters,
                fileTitle = fileTitlePointer,
                maxFileTitle = maxFileTitleCharacters,
                title = titlePointer,
                flags = FileMustExist | PathMustExist | NoChangeDirectory
            };

            if (!GetOpenFileName(ref dialog))
                return false;

            path = Marshal.PtrToStringUni(filePointer);
            return !string.IsNullOrWhiteSpace(path);
        }
        finally
        {
            if (titlePointer != IntPtr.Zero) Marshal.FreeHGlobal(titlePointer);
            if (fileTitlePointer != IntPtr.Zero) Marshal.FreeHGlobal(fileTitlePointer);
            if (filePointer != IntPtr.Zero) Marshal.FreeHGlobal(filePointer);
            if (filterPointer != IntPtr.Zero) Marshal.FreeHGlobal(filterPointer);
        }
#else
        return false;
#endif
    }

    private static void ZeroBuffer(IntPtr buffer, int characterCount)
    {
        for (int i = 0; i < characterCount; i++)
            Marshal.WriteInt16(buffer, i * sizeof(char), 0);
    }
}
