using System;

namespace FeatherLine {
    // The transport reserves nine-byte frames with type 4 for appearance.
    // v2 uses two format bits, fourteen equipment bits and ten base-27 digits.
    public static class KitPacket {
        public static byte[] Encode(string tag,int hand,int build,int kit,int bat,int line,int tension,int style,bool ack){
            if(string.IsNullOrEmpty(tag)||tag.Length>10)throw new ArgumentException("tag");
            ulong name=0;
            foreach(char c in tag){
                if(c<'A'||c>'Z')throw new ArgumentException("tag");
                name=name*27+(uint)(c-'A'+1);
            }
            int fields=hand | build<<1 | kit<<3 | bat<<5 | line<<7 | tension<<9 | style<<12;
            ulong raw=name<<16 | (uint)(fields<<2) | (ack?3u:2u);
            var data=new byte[9];data[0]=4;
            for(int i=1;i<=8;i++){data[i]=(byte)raw;raw>>=8;}
            return data;
        }
        public static bool Decode(byte[] data,out string tag,out int fields){
            tag="";fields=0;
            if(data==null || data.Length!=9 || data[0]!=4)return false;
            if(data[1]==1){
                if(data[6]>=32 || data[7]>=80 || data[8]>=3)return false;
                tag=System.Text.Encoding.ASCII.GetString(data,2,4).TrimEnd((char)0);
                fields=data[6]|data[7]<<5|data[8]<<12;
            }else{
                if((data[1]&2)==0)return false;
                ulong raw=0;
                for(int i=8;i>0;i--)raw=raw<<8 | data[i];
                fields=(int)((raw>>2)&16383);
                for(ulong n=raw>>16;n>0;n/=27){
                    if(n%27==0 || tag.Length==10)return false;
                    tag=(char)('A'-1+(int)(n%27))+tag;
                }
            }
            foreach(char c in tag)if(c<'A'||c>'Z')return false;
            return tag.Length>0 && ((fields>>1)&3)<3 && ((fields>>5)&3)<3 &&
                ((fields>>7)&3)<3 && ((fields>>9)&7)<5 && (fields>>12)<3;
        }
    }
}
