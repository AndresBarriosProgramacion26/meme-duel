using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MemeDuel
{
    internal sealed partial class Prints
    {
        // Only decode artwork masks when their corresponding public prints are
        // visible. They share that print's eviction and never follow a reframed
        // picture, a private replacement, an unresolved picture or a back.
        readonly Dictionary<int,Texture2D> subjects=new Dictionary<int,Texture2D>();
        readonly Dictionary<int,int> coverageAt=new Dictionary<int,int>();
        byte[] coverageData;
        void ReadCoverage()
        {
            var resource=Resources.Load<TextAsset>("GameArt/subjects");
            if(!resource)throw new InvalidDataException("Missing print coverage");
            coverageData=resource.bytes;
            using(var stream=new MemoryStream(coverageData,false))
            using(var input=new BinaryReader(stream)){
                if(input.ReadUInt32()!=0x3146444D)throw new InvalidDataException("Invalid print coverage");
                while(stream.Position<stream.Length){
                    string code=input.ReadString();
                    int id=library.Id(code);
                    if(id<0||coverageAt.ContainsKey(id))throw new InvalidDataException(code);
                    coverageAt[id]=(int)stream.Position;
                    int size=input.ReadInt32();
                    if(size<=0||size>100000||size>stream.Length-stream.Position)throw new InvalidDataException(code);
                    stream.Position+=size;
                }
            }
        }
        internal Texture2D Subject(int id)
        {
            if(id<0||id>=library.cards.Length||Customized(id)||Pending(id))return null;
            if(subjects.TryGetValue(id,out var map))return map;
            if(coverageData==null)ReadCoverage();
            if(!coverageAt.TryGetValue(id,out int start))return null;
            var data=new byte[BitConverter.ToInt32(coverageData,start)];
            Buffer.BlockCopy(coverageData,start+4,data,0,data.Length);
            map=new Texture2D(2,2,TextureFormat.RGBA32,true,true){
                name="Subject "+library.cards[id].original.code,
                wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            if(!map.LoadImage(data,true)||map.width!=256||map.height!=256){
                Object.Destroy(map);
                throw new InvalidDataException("Invalid mask "+library.cards[id].original.code);
            }
            subjects[id]=map;
            return map;
        }
        void FreeSubject(int id)
        {
            if(subjects.TryGetValue(id,out var map)){subjects.Remove(id);Object.Destroy(map);}
        }
        void FreeSubjects()
        {
            foreach(var tex in subjects.Values)if(tex)Object.Destroy(tex);
            subjects.Clear();
            coverageAt.Clear();
            coverageData=null;
        }
    }
}