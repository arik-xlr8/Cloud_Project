using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SkiaSharp;
using ToothFairy;
using Xunit;
public sealed class AttachmentTests
{
    public static byte[] SyntheticImage(int width=640,int height=360){using var bitmap=new SKBitmap(width,height);bitmap.Erase(new SKColor(20,184,166));using var image=SKImage.FromBitmap(bitmap);using var data=image.Encode(SKEncodedImageFormat.Png,100);return data.ToArray();}
    public static async Task<HttpResponseMessage> Upload(HttpClient c,string patient,byte[] bytes,string type="image/png",string? key=null){using var req=new HttpRequestMessage(HttpMethod.Post,$"/api/v1/patients/{patient}/attachments/upload?category=before"){Content=new ByteArrayContent(bytes)};req.Content.Headers.ContentType=new MediaTypeHeaderValue(type);req.Headers.Add("Idempotency-Key",key??Guid.NewGuid().ToString());return await c.SendAsync(req);}
    [Fact] public async Task SyntheticUploadGeneratesPrivateThumbnailAndDeletionDeniesRead()
    {
        using var f=new ApiFixture();using var c=await f.Login();using var admin=await f.Login(true);await ClinicalTest.Initialize(c);var p=ClinicalTest.Id(await ClinicalTest.Patient(c));var response=await Upload(c,p,SyntheticImage());response.EnsureSuccessStatusCode();var a=await response.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal("ready",a.GetProperty("status").GetString());Assert.Equal("local",a.GetProperty("processingProvider").GetString());
        var content=await c.GetAsync($"/api/v1/attachments/{ClinicalTest.Id(a)}/content");Assert.Equal("image/jpeg",content.Content.Headers.ContentType?.MediaType);var bytes=await content.Content.ReadAsByteArrayAsync();using var thumbnail=SKBitmap.Decode(bytes);Assert.Equal(512,thumbnail.Width);Assert.DoesNotContain("Exif",System.Text.Encoding.ASCII.GetString(bytes));
        Assert.Equal(HttpStatusCode.Forbidden,(await admin.GetAsync($"/api/v1/attachments/{ClinicalTest.Id(a)}/content")).StatusCode);using var anonymous=f.Client();Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.GetAsync($"/api/v1/attachments/{ClinicalTest.Id(a)}/content")).StatusCode);
        await ClinicalTest.Send(c,"DELETE",$"/attachments/{ClinicalTest.Id(a)}",new{},ClinicalTest.Etag(a));Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync($"/api/v1/attachments/{ClinicalTest.Id(a)}/content")).StatusCode);
    }
    [Fact] public async Task OversizeCorruptAndFalseMimeAreRejected()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=ClinicalTest.Id(await ClinicalTest.Patient(c));Assert.Equal(HttpStatusCode.RequestEntityTooLarge,(await Upload(c,p,new byte[5_000_001])).StatusCode);Assert.Equal(HttpStatusCode.BadRequest,(await Upload(c,p,[1,2,3,4,5])).StatusCode);Assert.Equal(HttpStatusCode.UnsupportedMediaType,(await Upload(c,p,SyntheticImage(),"image/jpeg")).StatusCode);
        var list=await c.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{p}/attachments");Assert.All(list.GetProperty("items").EnumerateArray(),a=>Assert.Equal("rejected",a.GetProperty("status").GetString()));
    }
    [Fact] public void DecoderRejectsOversizedAxesAndMultipleFrames()
    {
        var processor=new LocalImageProcessor();Assert.Throws<DomainException>(()=>processor.Thumbnail(SyntheticImage(8193,1),"image/png"));
        var bytes=SyntheticImage(16,16);var animated=new byte[bytes.Length+20];Array.Copy(bytes,0,animated,0,33);System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(animated.AsSpan(33,4),8);System.Text.Encoding.ASCII.GetBytes("acTL").CopyTo(animated,37);System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(animated.AsSpan(41,4),2);Array.Copy(bytes,33,animated,53,bytes.Length-33);Assert.Throws<DomainException>(()=>processor.Thumbnail(animated,"image/png"));
    }
    [Fact] public async Task UploadReplayCreatesOneAttachment()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=ClinicalTest.Id(await ClinicalTest.Patient(c));var bytes=SyntheticImage();var key=Guid.NewGuid().ToString();var first=await(await Upload(c,p,bytes,key:key)).Content.ReadFromJsonAsync<JsonElement>();var replay=await(await Upload(c,p,bytes,key:key)).Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(ClinicalTest.Id(first),ClinicalTest.Id(replay));Assert.Single((await c.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{p}/attachments")).GetProperty("items").EnumerateArray());
    }
}
