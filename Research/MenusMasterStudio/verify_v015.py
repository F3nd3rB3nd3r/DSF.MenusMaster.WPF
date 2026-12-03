#!/usr/bin/env python3
import csv,json,collections
from pathlib import Path
p=Path(__file__).parent/'retail_channels'
def rows(n):
 with (p/n).open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
s=json.loads((p/'summary.json').read_text());d=rows('descriptor_occurrences.csv');c=rows('catalog.csv');t=rows('scene_tracks.csv');inv=rows('payload_inventory.csv');f=rows('generated_fixture_comparison.csv');r=rows('static_range_exceptions.csv')
assert len(inv)==s['payloads']==11 and len(d)==6138 and len(c)==494
assert all((int(x['standard']),int(x['extended']),int(x['groups']),int(x['sentinels']))==(229,265,63,1) for x in inv)
assert {int(x['id']) for x in c if x['kind']=='standard'}==set(range(230))-{201}
assert not s['metadata_conflicts'] and not s['missing_in_some_payload']
assert s['standard_historical_name_matches']==216 and s['standard_ad_additions']==13
assert len(t)==s['tracks']==s['matched']==61515 and s['type_exceptions']==0
assert s['observed_standard_ids']==80 and s['observed_extended_ids']==0
lookup={(x['file'],x['sdf'],x['id']):x for x in d if x['kind'] in ('standard','extended')}
expected={'5':'CChannelAnimatorInt','6':'CChannelAnimatorSingleValue','7':'CChannelAnimatorString'}
for x in t:
 z=lookup[x['file'],x['sdf'],x['id']];assert x['channel_name']==z['name'] and x['descriptor_type']==z['type_word']
 assert (x['track_type']=='0' and x['animator']==expected[z['type_word']]) or (x['track_type']==z['type_word'] and x['animator']=='none')
assert len(f)==6 and all(x['descriptor_metadata_equal_to_original']=='True' and x['unresolved_tracks']=='0' for x in f)
assert [int(x['track_delta']) for x in f]==[0,0,0,0,22,0]
assert len(r)==11 and all(float(x['value'])>float(x['hint_high']) for x in r)
assert sum(int(x['samples']) for x in rows('static_numeric_ranges.csv'))==13480
print('PASS: 11 AD payloads, 6138 descriptors, 494 IDs; 216 July names matched, 13 AD-only; 61515 named and type-matched track occurrences; old generated fixture retains metadata with 22 added tracks; 11 range-hint exceptions preserved.')
print('AB payloads excluded; group candidates and range semantics not authenticated as runtime behavior. No Windows/game execution.')
