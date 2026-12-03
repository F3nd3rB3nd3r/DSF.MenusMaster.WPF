#!/usr/bin/env python3
"""Audit descriptor range hints and the old generated-button fixture without editing it."""
import argparse, csv, hashlib, collections, struct, math, json
from pathlib import Path
from recover_ad_channels import recover, scene_usage, Sdf, chunks, write, readcsv, hx

def main():
    p=argparse.ArgumentParser();p.add_argument('folders',type=Path,nargs='+');p.add_argument('--catalog-dir',type=Path,default=Path('retail_channels'));a=p.parse_args();d=a.catalog_dir
    def load(f,sha):
        path=next((x/f for x in a.folders if (x/f).is_file()),None)
        assert path is not None,f
        b=path.read_bytes();assert hashlib.sha256(b).hexdigest()==sha,f;return b
    cat={int(x['id']):x for x in readcsv(d/'catalog.csv')}; vals=collections.defaultdict(list);exc=[];blob={};nonfinite=0
    for x in readcsv(d/'scene_tracks.csv'):
        if x['track_type'] not in ('5','6') or not x['value_ref']:continue
        f=x['file'];i=int(x['id']);c=cat[i]
        if f not in blob:blob[f]=load(f,x['sha256'])
        v=struct.unpack_from('<i' if x['track_type']=='5' else '<f',blob[f],int(x['sdf'],16)+20+int(x['value_ref'],16))[0]
        if not math.isfinite(v):nonfinite+=1;continue
        lo,hi=float(c['range_a_candidate']),float(c['range_b_candidate']);vals[i].append(v)
        if not lo<=v<=hi:exc.append(dict(**x,value=v,hint_low=lo,hint_high=hi))
    write(d/'static_range_exceptions.csv',exc)
    write(d/'static_numeric_ranges.csv',[dict(id=i,name=cat[i]['name'],samples=len(v),observed_min=min(v),observed_max=max(v),hint_low=cat[i]['range_a_candidate'],hint_high=cat[i]['range_b_candidate'],outside_hint=sum(not float(cat[i]['range_a_candidate'])<=x<=float(cat[i]['range_b_candidate']) for x in v)) for i,v in sorted(vals.items())])
    fixture_names=['GUI_FrontEnd(10).fchunk','GUI_FrontEnd_ChapterSelect_Control.fchunk','GUI_FrontEnd_ChapterSelect_NewButton.fchunk']; hashes=['f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28','92f1ad7872af6d2dfc2ec7f3ee54a243c06b9c61837398dee6fdce613df66f41','c294d5be2677fcf84779eccb9d52df04a1fc9d65d53a0ddedae005e84713b8bd']
    results=[];baseline={};fields=['name','type_word','flags_hex','category_word','field_24','field_28','field_2c','range_a_candidate','range_b_candidate']
    for j,(f,sha) in enumerate(zip(fixture_names,hashes)):
        b=load(f,sha)
        for idx,(o,n) in enumerate(chunks(b)):
            s=Sdf(b,o,n);r,ix,first,end,ds=recover(s);reg={x['id']:x for x in ds if x['kind'] in ('standard','extended')};comp={i:tuple(x[k] for k in fields) for i,x in reg.items()};use,stats=scene_usage(s,reg)
            if j==0:baseline[idx]=(comp,len(use))
            old,oldcount=baseline[idx];assert old==comp;assert all(x['status']=='matched' for x in use)
            results.append(dict(file=f,sha256=sha,payload_index=idx,sdf=hx(o),menu=hx(r),channel_table=hx(ix),descriptors=len(ds),id_count=len(reg),descriptor_metadata_equal_to_original=old==comp,tracks=len(use),track_delta=len(use)-oldcount,unresolved_tracks=0))
    write(d/'generated_fixture_comparison.csv',results)
    print(json.dumps(dict(finite_numeric_static_samples=sum(map(len,vals.values())),nonfinite_samples=nonfinite,range_hint_exceptions=len(exc),fixture_payloads=len(results),fixture_catalog_comparisons_passed=sum(x['descriptor_metadata_equal_to_original'] for x in results)),indent=2))
if __name__=='__main__':main()
