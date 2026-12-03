namespace DSF.MenusMaster.Core;

public sealed record LiteralActionCallEdge(string SourceScope,string SourceName,string DestinationScope,string DestinationName,string Expression);
public sealed record LiteralActionCallGraph(IReadOnlyList<LiteralActionCallEdge> Edges,int UnresolvedExpressions);
public sealed partial class Package {
    // Build the graph for a single page's local/global resolution context. Do not
    // infer edges for dynamic expressions, foreign page qualifiers or native
    // dispatch mechanisms. Every possible serialized branch is considered.
    private static Dictionary<string,string> ActionScopeNames(Page p,AdGraph g){
        var names=new Dictionary<string,string>(StringComparer.Ordinal);int menu=RequiredPtr(g,p.Offset+0xb8);
        foreach(var (kind,field) in new[]{("local",p.Offset+0xb0),("global",menu+0x22c)}){
            if(g.Ptr(field) is not int c)continue;
            foreach(int a in GraphChain(g,g.Ptr(c+8),60,64))names.Add($"{kind}:{a}",g.Name(RequiredPtr(g,a)));
        }return names;
    }
    private static LiteralActionCallGraph BuildLiteralActionCallGraph(Page p,AdGraph g,List<LogicExpression> rows,Dictionary<string,string> names){
        var edges=new List<LiteralActionCallEdge>();int unresolved=0;
        var byName=names.GroupBy(x=>x.Value,StringComparer.OrdinalIgnoreCase).ToDictionary(x=>x.Key,x=>x.Select(y=>y.Key).ToArray(),StringComparer.OrdinalIgnoreCase);
        foreach(var r in rows.Where(r=>names.ContainsKey(r.Scope)&&r.Atoms.Any(a=>a.Function=="DoAction"))){
            var call=LiteralCall(r,g);if(call==null||call.Name!="DoAction"||call.Arguments.Length<2||call.Arguments[0].Type!=1||call.Arguments[1].Type!=7||call.Arguments[1].Text is not string target){unresolved++;continue;}
            if(call.Arguments[0].Raw==0)continue;
            if(call.Arguments.Length>2&&(call.Arguments[2].Type!=7||(call.Arguments[2].Text!=""&&call.Arguments[2].Text!=p.Name))){unresolved++;continue;}
            if(!byName.TryGetValue(target,out var matches)){unresolved++;continue;}
            // Ambiguous names conservatively contribute every candidate edge.
            if(matches.Length!=1)unresolved++;
            foreach(string dest in matches)edges.Add(new(r.Scope,names[r.Scope],dest,names[dest],r.Id));
        }
        return new(edges,unresolved);
    }
    public LiteralActionCallGraph ReadLiteralActionCallGraph(int sdf,int page){var p=Pages.Single(x=>x.Sdf==sdf&&x.Offset==page&&x.Version==173);var g=new AdGraph(this,sdf);return BuildLiteralActionCallGraph(p,g,ReadLogic(p,g),ActionScopeNames(p,g));}
    private static void RejectNewLiteralActionCycle(Page p,AdGraph g,List<LogicExpression> rows,string source,string target){
        var names=ActionScopeNames(p,g);Need(names.ContainsKey(source),"Missing action scope");var graph=BuildLiteralActionCallGraph(p,g,rows,names);var adjacency=graph.Edges.GroupBy(e=>e.SourceScope).ToDictionary(x=>x.Key,x=>x.Select(e=>e.DestinationScope).Distinct().ToArray());
        var queue=new Queue<string>(names.Where(n=>string.Equals(n.Value,target,StringComparison.OrdinalIgnoreCase)).Select(n=>n.Key));Need(queue.Count>0,"Missing action destination");var seen=new HashSet<string>(StringComparer.Ordinal);
        while(queue.TryDequeue(out var scope)){
            if(!seen.Add(scope))continue;
            Need(scope!=source,"Direct or indirect recursive literal DoAction invocation is not supported");
            if(adjacency.TryGetValue(scope,out var successors))foreach(string next in successors)queue.Enqueue(next);
        }
    }
}
