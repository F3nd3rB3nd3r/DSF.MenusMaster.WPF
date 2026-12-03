#!/usr/bin/env python3
"""Read-only AD authoring channel catalog and scene usage. No game code execution."""
import argparse, csv, json, math, collections, struct, hashlib
from pathlib import Path
from trace_ad import Sdf, chunks, u, chain

def write(path,rows):
    if rows:
        with path.open('w',encoding='utf-8-sig',newline='') as f:
            w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
def hx(x):return '' if x is None else f'0x{x:X}'
def readcsv(p):
    with p.open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def root(s):
    b=s.b;e=s.start+u(b,s.base+16);nr,nv,nc=struct.unpack_from('<III',b,e+4);tail=e+20+4*(nr+nv)+64*nc
    r=s.p(u(b,tail));assert s.c[r]=='CMenu';return r

def recover(s):
    size=u(s.b,s.base+16); r=root(s); ix=s.p(r+0x29c);assert ix is not None
    # Slot zero is the Channels group; ordinary channel N is slot N+1.
    assert 0<=ix<=size-4*233
    def desc(p):
        if not 0<=p<=size-72:return None
        w=struct.unpack_from('<18I',s.b,s.start+p);a=s.p(p+8);ln=w[3]>>16
        if a is None or w[3]&65535!=1 or not 1<ln<=256 or not 0<=a<=size-ln:return None
        raw=s.b[s.start+a:s.start+a+ln]
        if raw[-1:]!=b'\0' or any(c<32 or c>126 for c in raw[:-1]):return None
        return w,raw[:-1].decode('ascii')
    group=s.p(ix);assert group is not None and desc(group-8)[1]=='Channels' and desc(group-8)[0][4]==0xfffffffe
    records={}; numeric={}
    for i in range(230):
        q=s.p(ix+4*(i+1));
        if q is None:
            assert s.w(ix+4*(i+1))==0
            continue
        d=desc(q-8);assert d and d[0][4]==i and d[0][9]==0xffffffff
        numeric[i]=q-8
    assert len(numeric)==229 and set(range(230))-set(numeric)=={201}
    sentinel=s.p(ix+4*232);assert sentinel is not None and desc(sentinel-8)[0][4]==0xffffffff and desc(sentinel-8)[1]=='(not a channel)'
    p=min(*numeric.values(),sentinel-8);start=p
    # Physical descriptor block extends past standard IDs into groups and plugin descriptors.
    while True:
        d=desc(p)
        if not d:break
        records[p]=d;p+=72
    assert set(numeric.values())<=records.keys()
    assert sentinel-8 in records and sum(w[4]==0xffffffff for w,n in records.values())==1
    bynode={p+8:(p,w,n) for p,(w,n) in records.items()}
    heads=collections.defaultdict(list)
    for p,(w,n) in records.items():
        if w[4]==0xfffffffe and s.p(p+68) is not None:
            assert s.p(p+68) in bynode
            heads[s.p(p+68)].append(n)
    data=[]
    for p,(w,n) in records.items():
        i=w[4];kind='group' if i==0xfffffffe else 'sentinel' if i==0xffffffff else 'standard' if i<4096 else 'extended'
        parent=s.p(p+4); g=bynode.get(parent)
        group_name=g[2] if g and g[1][4]==0xfffffffe else ''
        group_status='raw_link_to_group' if group_name else 'null_or_unregistered' if parent is None else 'unresolved_or_non_group'
        head_groups=heads.get(p+8,[])
        candidate=' | '.join(head_groups) if head_groups else group_name
        candidate_source='group_child_pointer' if head_groups else 'raw_link_candidate' if group_name else 'unknown'
        floats=[struct.unpack('<f',struct.pack('<I',w[j]))[0] for j in (14,15)]
        data.append(dict(record=hx(p),file_offset=hx(s.start+p),embedded_node=hx(p+8),name=n,id=i,id_hex=hx(i),kind=kind,name_slot=hx(p+8),name_target=hx(w[2]),type_word=w[5],flags_hex=hx(w[6]),category_word=w[7],field_24=hx(w[9]),field_28=w[10],field_2c=hx(w[11]),group_node=hx(parent),group_name=group_name,group_status=group_status,group_candidate=candidate,group_candidate_source=candidate_source,child_candidate=hx(s.p(p+68)),range_a_candidate=floats[0],range_b_candidate=floats[1],raw_words=' '.join(f'{v:08X}' for v in w)))
    return r,ix,start,max(records)+72,data

def scene_usage(s,registry):
    out=[];stats=collections.Counter();size=u(s.b,s.base+16)
    def walk(head,off,minsize):
        seen=set()
        while head is not None:
            assert 0<=head<=size-minsize and head not in seen;seen.add(head);yield head;head=s.p(head+off)
    for page,name in s.pages.items():
        group=s.p(page+0xc4)
        if group is None:stats['no_scene_group']+=1;continue
        assert s.p(group+8)==page
        for scene in walk(s.p(group+0xc),0x28,0x130):
            assert s.p(scene+0xc)==group;stats['scenes']+=1
            for item in walk(s.p(scene+0x40),12,16):
                obj=s.p(item+4); assert obj is not None;stats['members']+=1
                cls=s.c.get(obj,'unknown')
                for t in walk(s.p(item+8),20,24):
                    i=s.w(t+12);typ=s.w(t+16);a=s.p(t+4);v=s.p(t+8)
                    ac=s.c.get(a,'unknown') if a is not None else 'none'
                    ds=registry.get(i);status='matched' if ds else 'unregistered'
                    out.append(dict(page=name,page_offset=hx(page),scene=s.name(s.p(scene)),scene_offset=hx(scene),object=s.name(s.p(obj+4)),object_offset=hx(obj),object_class=cls,track_offset=hx(t),file_offset=hx(s.start+t),id=i,id_hex=hx(i),channel_name=ds['name'] if ds else '',descriptor_type=ds['type_word'] if ds else '',track_type=typ,animator=ac,animator_ref=hx(a),value_ref=hx(v),status=status))
    return out,stats

def main():
    ap=argparse.ArgumentParser();ap.add_argument('inputs',nargs='+',type=Path);ap.add_argument('--out',type=Path,default=Path('retail_channels'));ap.add_argument('--historical',type=Path,default=Path(__file__).with_name('july_channel_label_differential.csv'));a=ap.parse_args();a.out.mkdir(parents=True,exist_ok=True)
    defs=[];uses=[];inventory=[];skipped=[];catalogs=[]
    for f in a.inputs:
        b=f.read_bytes();sha=hashlib.sha256(b).hexdigest()
        for off,n in chunks(b):
            ver=u(b,off+4)
            if ver!=173:skipped.append(dict(file=f.name,sha256=sha,sdf=hx(off),version=ver,reason='not AD'));continue
            s=Sdf(b,off,n);r,ix,first,end,rows=recover(s);reg={x['id']:x for x in rows if x['kind'] in ('standard','extended')};assert len(reg)==sum(x['kind'] in ('standard','extended') for x in rows)
            use,st=scene_usage(s,reg);k=dict(file=f.name,sha256=sha,sdf=hx(off),sdf_sha256=hashlib.sha256(b[off:off+n]).hexdigest());defs.extend(dict(**k,**x) for x in rows);uses.extend(dict(**k,**x) for x in use)
            cnt=collections.Counter(x['kind'] for x in rows)
            inventory.append(dict(**k,root=hx(r),index=hx(ix),block_first=hx(first),block_end_exclusive=hx(end),pages=len(s.pages),scenes=st['scenes'],members=st['members'],tracks=len(use),matched=sum(x['status']=='matched' for x in use),standard=cnt['standard'],extended=cnt['extended'],groups=cnt['group'],sentinels=cnt['sentinel'],unresolved_standard_groups=sum(x['kind']=='standard' and not x['group_candidate'] for x in rows)))
            catalogs.append(reg);print(f.name,hx(off),dict(cnt),len(use),collections.Counter(x['status'] for x in use),flush=True)
    assert catalogs
    base=catalogs[0]; standard={i for i in base if i<4096};hist={int(x['decimal_id']):x for x in readcsv(a.historical)}
    counts=collections.Counter(x['id'] for x in uses); by=collections.defaultdict(list)
    for x in uses:by[x['id']].append(x)
    combined=[]
    fields=('name','type_word','flags_hex','category_word','field_24','field_28','field_2c','range_a_candidate','range_b_candidate')
    for i in sorted(set().union(*(set(c) for c in catalogs))):
        variants=[c[i] for c in catalogs if i in c];d=variants[0];groups=sorted({x['group_candidate'] for x in variants if x['group_candidate']});unique={tuple(x[k] for k in fields) for x in variants}; h=hist.get(i)
        combined.append(dict(id=i,id_hex=hx(i),name=d['name'],kind=d['kind'],payloads=len(variants),metadata_variants=len(unique),groups=' | '.join(groups),group_candidate_payloads=sum(bool(x['group_candidate']) for x in variants),group_evidence_sources=' | '.join(sorted({x['group_candidate_source'] for x in variants})),type_word=d['type_word'],flags_hex=d['flags_hex'],category_word=d['category_word'],field_24=d['field_24'],field_28=d['field_28'],field_2c=d['field_2c'],range_a_candidate=d['range_a_candidate'],range_b_candidate=d['range_b_candidate'],historical_name=h['names'] if h else '',historical_comparison='same_name' if h and h['names']==d['name'] else 'different_name' if h else 'not_in_July_standard_registry' if i<4096 else 'extended_not_in_standard_comparison',scene_occurrences=counts[i],observed_object_classes=' | '.join(sorted({x['object_class'] for x in by[i]})),observed_track_types=' | '.join(str(t) for t in sorted({x['track_type'] for x in by[i]})),observed_animators=' | '.join(sorted({x['animator'] for x in by[i]}))))
    expected_animators={5:'CChannelAnimatorInt',6:'CChannelAnimatorSingleValue',7:'CChannelAnimatorString'}
    mismatches=[x for x in uses if x['status']!='matched' or (x['track_type'] in (5,6,7) and (x['descriptor_type']!=x['track_type'] or x['animator']!='none')) or (x['track_type']==0 and expected_animators.get(x['descriptor_type'])!=x['animator']) or x['track_type'] not in (0,5,6,7)]
    cls=collections.Counter((x['object_class'],x['id'],x['channel_name']) for x in uses)
    class_usage=[dict(object_class=k[0],id=k[1],channel_name=k[2],track_count=v) for k,v in sorted(cls.items())]
    for name,rows in [('descriptor_occurrences.csv',defs),('catalog.csv',combined),('scene_tracks.csv',uses),('payload_inventory.csv',inventory),('skipped_non_ad.csv',skipped),('track_type_exceptions.csv',mismatches),('class_channel_usage.csv',class_usage)]:write(a.out/name,rows)
    summary=dict(unique_sdf_binary_hashes=len({x['sdf_sha256'] for x in inventory}),payloads=len(inventory),files=len({x['file'] for x in inventory}),standard=len(standard),extended=len(base)-len(standard),groups=inventory[0]['groups'],descriptor_occurrences=len(defs),unique_catalog_ids=len(combined),metadata_conflicts=[x['id_hex'] for x in combined if x['metadata_variants']!=1],missing_in_some_payload=[x['id_hex'] for x in combined if x['payloads']!=len(catalogs)],standard_historical_name_matches=sum(x['historical_comparison']=='same_name' for x in combined),standard_ad_additions=sum(x['historical_comparison']=='not_in_July_standard_registry' for x in combined),tracks=len(uses),matched=sum(x['status']=='matched' for x in uses),observed_ids=len(counts),observed_standard_ids=len(set(counts)&standard),observed_extended_ids=len(set(counts)&(set(base)-standard)),type_exceptions=len(mismatches),static_tracks=sum(x['track_type'] in (5,6,7) for x in uses),groups_unresolved_standard=sum(x['unresolved_standard_groups'] for x in inventory),skipped=skipped)
    (a.out/'catalog.json').write_text(json.dumps({'revision':173,'purpose':'read-only terminology; not an edit capability registry','channels':combined},indent=2,ensure_ascii=False)+'\n')
    (a.out/'summary.json').write_text(json.dumps(summary,indent=2)+'\n');print(json.dumps(summary,indent=2))
if __name__=='__main__':main()
