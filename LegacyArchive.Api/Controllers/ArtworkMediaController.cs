using LegacyArchive.Application.DTOs;
using LegacyArchive.Application.Interfaces;
using LegacyArchive.Application.Models;
using LegacyArchive.Application.Security;
using LegacyArchive.Application.Validators.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LegacyArchive.Api.Controllers;

[ApiController]
[Route("api/artworks/{artworkId:guid}/media")]
public class ArtworkMediaController : ControllerBase
{
    private readonly IMediaService _mediaService;

    public ArtworkMediaController(IMediaService mediaService)
    {
        _mediaService = mediaService;
    }

    [HttpPost]
    [RequestSizeLimit(MediaRules.MaxFileSizeBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = MediaRules.MaxFileSizeBytes + 1024 * 1024)]
    public async Task<IActionResult> Upload(
        Guid artworkId, IFormFile file, CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        var request = new UploadMediaRequest
        {
            Content = stream,
            FileName = file.FileName,
            Length = file.Length
        };

        var media = await _mediaService.UploadAsync(artworkId, request, cancellationToken);

        return Created(media.OriginalUrl, media);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAll(Guid artworkId, CancellationToken cancellationToken)
    {
        var media = await _mediaService.GetByArtworkAsync(artworkId, cancellationToken);
        return Ok(media);
    }

    [AllowAnonymous]
    [HttpGet("{mediaId:guid}/{variant}")]
    public async Task<IActionResult> GetPublicContent(
    Guid artworkId, Guid mediaId, MediaVariant variant, CancellationToken cancellationToken)
    {
        if (variant == MediaVariant.Original)
            return NotFound();

        return await ServeMediaAsync(artworkId, mediaId, variant, cancellationToken);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("{mediaId:guid}/original")]
    public async Task<IActionResult> GetOriginal(
        Guid artworkId, Guid mediaId, CancellationToken cancellationToken)
    {
        return await ServeMediaAsync(artworkId, mediaId, MediaVariant.Original, cancellationToken);
    }

    private async Task<IActionResult> ServeMediaAsync(
        Guid artworkId, Guid mediaId, MediaVariant variant, CancellationToken cancellationToken)
    {
        var content = await _mediaService.GetContentAsync(artworkId, mediaId, variant, cancellationToken);

        if (variant == MediaVariant.Original)
        {
            Response.Headers.CacheControl = "private, no-store";
            return File(content.Content, content.ContentType, content.FileName, enableRangeProcessing: true);
        }

        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return File(content.Content, content.ContentType, enableRangeProcessing: true);
    }

    [HttpDelete("{mediaId:guid}")]
    public async Task<IActionResult> Delete(Guid artworkId, Guid mediaId, CancellationToken cancellationToken)
    {
        await _mediaService.DeleteAsync(artworkId, mediaId, cancellationToken);
        return NoContent();
    }

    [HttpPut("order")]
    public async Task<IActionResult> Reorder(
    Guid artworkId, ReorderMediaRequest request, CancellationToken cancellationToken)
    {
        var media = await _mediaService.ReorderAsync(artworkId, request, cancellationToken);
        return Ok(media);
    }
}
