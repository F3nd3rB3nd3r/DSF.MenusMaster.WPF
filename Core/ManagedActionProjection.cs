namespace DSF.MenusMaster.Core;

public sealed record ActionChannelProjection(SceneSample Sample,int Applied,int Unchanged,int Conflicts,int Unsupported);
public static class ManagedActionProjection {
    // Explicit editor policy, not the native order of animation and callback writes.
    // Preserve authored samples on conflict; never invent unsupported channels.
    public static ActionChannelProjection MergeChannels(IReadOnlyList<MenuObject> objects,SceneSample? sample,IReadOnlyList<ActionChannelWrite> writes,bool camera){
        var by=objects.ToDictionary(o=>o.Offset);var values=sample?.Values.ToDictionary(x=>x.Key,x=>new Dictionary<int,double>(x.Value))??new Dictionary<int,Dictionary<int,double>>();
        int applied=0,unchanged=0,conflicts=0,unsupported=0;
        foreach(var write in writes){if(!by.TryGetValue(write.Object,out var o))throw new InvalidDataException("Action channel object outside page");
            foreach(var (channel,value) in write.Channels){
                bool two=o.Class is "CObjectSprite" or "CObjectText" or "CObjectMesh2D" or "CObjectEmpty2D";
                bool three=camera&&(o.Class is "CObjectSprite3D" or "CObjectText3D" or "CObjectEmpty3D" or "CObjectCamera" or "CObject3D");
                bool supported=two&&((channel is 0 or 1 or 4 or 5 or 25 or 34 or 35 or 58)||(o.Class!="CObjectEmpty2D"&&(channel is 57 or 59 or 60 or 61)))||three&&(channel is 14 or 15 or 16 or 23 or 24 or 25 or 57 or 58 or 59 or 60 or 61);
                // 3D dimensions/scale depend on constraint semantics; leave them trace-only for now.
                if(!supported||!double.IsFinite(value)||!float.IsFinite((float)value)||(channel==57&&(Math.Truncate(value)!=value||value<0||value>5))){unsupported++;continue;}
                double f=(float)value;if(!values.TryGetValue(o.Offset,out var ch))values.Add(o.Offset,ch=new());
                if(ch.TryGetValue(channel,out double prev)){if(prev==f)unchanged++;else conflicts++;continue;}
                if(sample!=null&&(sample.Conflicts>0||sample.Unresolved>0)){conflicts++;continue;}
                ch.Add(channel,f);applied++;
            }
        }return new(new SceneSample(sample?.Scene??-1,sample?.Frame??0,values,sample?.Unresolved??0,sample?.Conflicts??0),applied,unchanged,conflicts,unsupported);
    }
}
