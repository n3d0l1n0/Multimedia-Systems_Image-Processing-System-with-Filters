using System;

namespace MmsFormat
{
    public static class MsiKonstante
    {
        public static readonly byte[] Magija = { (byte)'M', (byte)'S', (byte)'I', (byte)'0' };
        public const int DuzinaMagije = 4;
        public const ushort Verzija = 0x0001;
        public const ushort DuzinaZaglavlja = 28;
        public const int OffsetMagija = 0;    
        public const int OffsetVerzija = 4;   
        public const int OffsetDuzinaZag = 6;  
        public const int OffsetSirina = 8;     
        public const int OffsetVisina = 12;   
        public const int OffsetKanali = 16;    
        public const int OffsetProstorBoja = 17; 
        public const int OffsetKompresija = 18;  
        public const int OffsetRezervisano = 19;  
        public const int OffsetMetaLen = 20;     
        public const int OffsetPikselLen = 24;    
        public const int OffsetMeta = 28;        
        public const long MaksimalnaVelicinaFajla = 64L * 1024 * 1024; 
        public const int MaksimalnaDimenzija = 20000; 
    }

    public enum ProstorBoja : byte
    {
        Linear = 0, 
        Rgb = 1,    
        YCbCr = 2,  
        Hsv = 3     
    }

    public enum TipKompresije : byte
    {
        Bez = 0,
        ShannonFano = 1,   
        Huffman = 2,      
        DownsamplingMpeg1 = 3, 
        DownsamplingMpeg2 = 4  
    }
}