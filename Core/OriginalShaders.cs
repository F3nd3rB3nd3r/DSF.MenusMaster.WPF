using System.Security.Cryptography;
namespace DSF.MenusMaster.Core;
public sealed record OriginalShader(string EffectUid,string Stage,int Offset,int Bytes,string Sha256,uint[] Code);
public sealed partial class Package {
    // Exact Stage 25 extracted bytecode spans from the authenticated PC FrontEnd.
    // The second pair also matched runtime capture hashes B1BAB43B / BDD42AB1.
    public IReadOnlyList<OriginalShader> ReadVerifiedFrontEndShaders(){
        Need(Sha256=="f122dea701d468424bdb07a44262aed5c2da11f34ed1688b97418853be279d28","Shader probe requires exact original retail PC FrontEnd");
        var rows=new (string uid,string stage,int offset,int size,string sha)[]{
            ("4af6eaab64000000","pixel",14564,892,"49ba18cf74d0b766589465ef3ba4c758545c6270d7519dc50a25c205b41f698b"),
            ("4af6eaab64000000","vertex",15480,1100,"c31f4c951a4cfc78b63a2be28e269bddaa3bb2ffc6ca9be96d7b3faed6246a4c"),
            ("3d53b8e264000000","pixel",18124,1692,"465dc5e7a8331104e866f88cbac779aa41e7d27395ef7d8c14f50f04a8030456"),
            ("3d53b8e264000000","vertex",19840,1004,"de0fdbba5dd31467738ba10ef2749e4be6adfbd43d1a322dfad7706180ce241d")};
        return ReadShaderRows(rows);
    }
    public IReadOnlyList<OriginalShader> ReadVerifiedSpriteShaders(){
        Need(Sha256=="1688e2c7865f7f5a399970b12340723413eea8fa51ea1f4a0249bb414265c651","Exact original retail SfxSprite.fchunk required");
        return ReadShaderRows(new (string uid,string stage,int offset,int size,string sha)[]{
            ("f8a36b8864000000","pixel",27480,604,"bd8421a97066af6592725251fac513e87a6b70e1ff3f4cd8718aa44d01171124"),
            ("f8a36b8864000000","vertex",28108,1036,"0c6f6bec3a168c539f5be20d5eeb68e3d2fd10728ec33584df1848242bd6a691"),
            ("be184b1a64000000","pixel",33640,712,"92426d75c8d106196363a215540148631a24acf47b251758ee68200fb4a35ea9"),
            ("be184b1a64000000","vertex",34376,3204,"83b37204b7978a5aa66446aff49beee8eda1434b6fbe04cc1b54c49520c8ba32")});
    }
    public IReadOnlyList<OriginalShader> ReadVerifiedMiscShaders(){
        Need(Sha256=="aec519cfabde5d625d4dfe4fe859021b7bbf6e1bcec427d21cc8a11a41621111","Exact original retail SfxMisc.fchunk required");
        return ReadShaderRows(new (string uid,string stage,int offset,int size,string sha)[]{
            ("be184b1a64000000","pixel",256360,712,"92426d75c8d106196363a215540148631a24acf47b251758ee68200fb4a35ea9"),
            ("be184b1a64000000","vertex",257096,3204,"83b37204b7978a5aa66446aff49beee8eda1434b6fbe04cc1b54c49520c8ba32"),
            ("f8b13d1d64000000","pixel",505680,1120,"42095e78a683a4ae58fe5492427061510f1e74f9aa3dd9c2065b5a524f6a3e49"),
            ("f8b13d1d64000000","vertex",506824,1820,"6bf336aa5b6a553ccc4a4d8c7a405d5fec4ff53ab244f4e989f3c1a9e640c476"),
            ("f8a36b8864000000","pixel",271240,604,"bd8421a97066af6592725251fac513e87a6b70e1ff3f4cd8718aa44d01171124"),
            ("f8a36b8864000000","vertex",271868,1036,"0c6f6bec3a168c539f5be20d5eeb68e3d2fd10728ec33584df1848242bd6a691"),
            ("175238df64000000","pixel",333828,972,"a2a67e170c76c0c91645f285a2312df98bf24a928976aaf525c144f435eb5381"),
            ("175238df64000000","vertex",334824,1228,"33fce938b9339fdb0ed466b94ef9e995d8f585042751bf5891a95ce0d04f9bb8"),
            ("9e6ef08464000000","pixel",652436,612,"9021cf115b2f304c50b6297bcbd9b925b444f404bf2a98694aaeb9a1883d8f43"),
            ("9e6ef08464000000","vertex",653072,916,"54cea3fec2658a86172f98511f7b56f2dd117800d58b1128eb8043443572d8dc"),
            ("42c24bf764000000","pixel",579284,624,"56aa5e9c5cac43d00e64ba818a81f216be493710c17733493d441035ff73ff6f"),
            ("42c24bf764000000","vertex",579932,836,"200a105712519ad2ba82733b0993e095291c8dc37e482497c12698d2da0fe714"),
            ("f03098a664000000","pixel",491012,956,"1b0080471640ba6bce370d0e587933b10ab111e014ad3687a6ab80ec398a320a"),
            ("f03098a664000000","vertex",491992,1544,"eac4863d3e61f8e49500214b9031ba60a90a42761a5015118120e5dfd6d06306"),
            ("e5a7aee664000000","pixel",479492,536,"f17bc85a0dbdb6f1cb443520e206c8d814e743eb07d51080a033a88065e6a4cd"),
            ("e5a7aee664000000","vertex",480052,836,"200a105712519ad2ba82733b0993e095291c8dc37e482497c12698d2da0fe714"),
            ("22c28b5564000000","pixel",738000,920,"2b9176f5991cdbb32bf050199f475bca0af1c6576179a78412afb69bffa129d5"),
            ("22c28b5564000000","vertex",738944,868,"a20059fbc64209a2abd60655130945781bc5d4b706fbe7d1e29ca4a7dfe9d850"),
            ("a857545264000000","pixel",449668,876,"37ea1e7f7e753316657d9ec1fcea49585d3002c36388c84a1a92c438e7a9eb39"),
            ("a857545264000000","vertex",450568,836,"200a105712519ad2ba82733b0993e095291c8dc37e482497c12698d2da0fe714"),
            ("1b3f339164000000","pixel",317784,1816,"8c1f573646dd821ee88bad9ca3554ab5f6adea968fea0f7e5500001a440d9618"),
            ("1b3f339164000000","vertex",319624,1228,"33fce938b9339fdb0ed466b94ef9e995d8f585042751bf5891a95ce0d04f9bb8"),
            ("4517174764000000","pixel",638060,1132,"e909b1d639fbc378b7ad531b0e05f92b6388524310be115b1bd8b0f34e788876"),
            ("4517174764000000","vertex",639216,2116,"8224d3907e721ce1ac66ee729043da82ae0741c55548487b1da689026c86c5ab"),
            ("c1d78aa764000000","pixel",835420,1632,"e558fcf5c1661d1d9f8a7953f207d20fa0abe1e052ce5e7b6729dddf87c9682f"),
            ("c1d78aa764000000","vertex",837076,2184,"ab77a85c3f2947377bf86924d54678e8c2e22d842ec2eae6142884abdf049630"),
            ("57a0f45f64000000","pixel",763048,2368,"750e65370f4068469c02323e31c14d802b7cd383dc59027bf5ba948b832620e5"),
            ("57a0f45f64000000","vertex",765440,868,"a20059fbc64209a2abd60655130945781bc5d4b706fbe7d1e29ca4a7dfe9d850"),
            ("3ddb71e264000000","pixel",751720,5472,"cd595c638990fb8b766cb8aba0bc489d07d1c9d94b427ecda8fc2b5b5a3a1c15"),
            ("3ddb71e264000000","vertex",757216,868,"a20059fbc64209a2abd60655130945781bc5d4b706fbe7d1e29ca4a7dfe9d850"),
            ("0fb4b59564000000","pixel",771400,2404,"4a63f6c238c2c648c2e922c403c893b147b08af385c5b54582f8bb94a855e0b7"),
            ("0fb4b59564000000","vertex",773828,868,"a20059fbc64209a2abd60655130945781bc5d4b706fbe7d1e29ca4a7dfe9d850"),
            ("fbd6b14564000000","pixel",249864,1172,"97ebe1b59d128d6cd1864956062149d53fa0c7cbb268769242b4c1dbdffe82ac"),
            ("fbd6b14564000000","vertex",251060,684,"469d42151dfe2f1aaa8450ae6576ec79d6ec1eb0373e991f857ee4e12be17bf3")});
    }
    private IReadOnlyList<OriginalShader> ReadShaderRows((string uid,string stage,int offset,int size,string sha)[] rows){
        var result=new List<OriginalShader>();foreach(var r in rows){Extent(r.offset,r.size);Need(Directory.Any(e=>e.Tag=="GPUS"&&r.offset>=e.Offset&&r.offset+r.size<=e.Offset+e.Length&&Directory.Any(i=>i.Tag=="GPCI"&&i.Parent==e.Parent&&i.Length==8&&Hex(i.Offset,8)==r.uid)),"Shader not contained in GPUS");Need(Convert.ToHexString(SHA256.HashData(data.AsSpan(r.offset,r.size))).ToLowerInvariant()==r.sha,"Shader hash mismatch");var code=Enumerable.Range(0,r.size/4).Select(i=>U(r.offset+4*i)).ToArray();Need(code[0]==(r.stage=="vertex"?0xfffe0300u:0xffff0300u)&&code[^1]==0xffffu,"Shader boundary mismatch");int p=1;while(p<code.Length-1){uint token=code[p];uint op=token&0xffffu;Need(op!=0xffffu,"Unexpected early shader END");int len=op==0xfffeu?(int)((token>>16)&0x7fff):(int)((token>>24)&15);Need(p+1+len<=code.Length-1,"Shader instruction extent");p+=1+len;}Need(p==code.Length-1,"Shader final token mismatch");result.Add(new(r.uid,r.stage,r.offset,r.size,r.sha,code));}return result;
    }
}
