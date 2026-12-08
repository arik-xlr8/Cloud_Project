namespace ToothFairy;
public static class AttachmentEndpoints
{
    public static void MapAttachments(this WebApplication app)
    {
        var api=app.MapGroup("/api/v1");
        api.MapGet("/patients/{id}/attachments",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>{s.Parent(t,o,id);var q=c.Request.Query;return s.Page(c,t,t.PatientChildren<Attachment>(o,id).Where(a=>a.Status!="deleted"&&(q["procedureId"].Count==0||a.ProcedureId==q["procedureId"])&&(q["category"].Count==0||a.Category==q["category"])).OrderByDescending(a=>a.CreatedAt).ThenBy(a=>a.Id));}));
        var cloud=app.Services.GetRequiredService<CloudOptions>().Enabled;
        if(cloud)
        {
            api.MapPost("/patients/{id}/attachments/authorize",async(string id,CloudUploadInput input,HttpContext c,CloudAttachmentService s)=>Results.Ok(await s.Authorize(c,id,input)));
            api.MapPost("/patients/{id}/attachments/upload",async(string id,HttpContext c,CloudAttachmentService s)=>Results.Created("/api/v1/attachments",await s.UploadProxy(c,id)));
            api.MapGet("/attachments/{id}/content-link",async(string id,HttpContext c,CloudAttachmentService s)=>Results.Ok(new{url=await s.Link(c,id,c.Request.Query["variant"].Count==0?"thumbnail":c.Request.Query["variant"].ToString()),expiresInSeconds=60}));
            api.MapGet("/attachments/{id}/content",async(string id,HttpContext c,CloudAttachmentService s)=>Results.Redirect(await s.Link(c,id,c.Request.Query["variant"].Count==0?"thumbnail":c.Request.Query["variant"].ToString())));
            api.MapPost("/attachments/{id}/reconcile",(string id,HttpContext c,CloudAttachmentService s)=>s.Reconcile(c,id));
            api.MapDelete("/attachments/{id}",async(string id,HttpContext c,CloudAttachmentService s)=>await s.Delete(c,id));
        }
        else
        {
            api.MapPost("/patients/{id}/attachments/upload",async(string id,HttpContext c,AttachmentService s)=>Results.Created("/api/v1/attachments",await s.Upload(c,id)));
            api.MapGet("/attachments/{id}/content",(string id,HttpContext c,AttachmentService s)=>s.Content(c,id,c.Request.Query["variant"].Count==0?"thumbnail":c.Request.Query["variant"].ToString()));
            api.MapPost("/attachments/{id}/reconcile",(string id,HttpContext c,AttachmentService s)=>s.Reconcile(c,id));
            api.MapDelete("/attachments/{id}",(string id,HttpContext c,AttachmentService s)=>s.Delete(c,id));
        }
        api.MapGet("/attachments/{id}",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>t.Need<Attachment>(o,id)));
    }
}
