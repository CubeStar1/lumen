using System;
using System.Collections.Generic;
using System.Threading;
using FloorPlanViz.Data;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace FloorPlanViz.Api
{
    public sealed class PlanApiClient
    {
        const int QuickTimeoutSeconds = 6;
        const int ImageTimeoutSeconds = 30;

        sealed class SaveRequest
        {
            public object Spec { get; set; }
            public string Name { get; set; }
        }

        sealed class MessageRequest
        {
            public string Text { get; set; }
            public int? Level { get; set; }
            public string Room { get; set; }
        }

        sealed class FurnishRequest
        {
            public int? Level { get; set; }
        }

        sealed class RenameRequest
        {
            public string Name { get; set; }
        }

        public sealed class Health
        {
            public string Status { get; set; }
            public string Model { get; set; }
        }

        readonly ApiSettings settings;

        public PlanApiClient(ApiSettings settings)
        {
            this.settings = settings;
        }

        string Url(string path) => $"{settings.BaseUrl}{path}";

        public Awaitable<Health> HealthAsync(CancellationToken cancellation) =>
            SendAsync<Health>(UnityWebRequest.Get(Url("/health")), cancellation, QuickTimeoutSeconds);

        public Awaitable<List<PlanSummary>> ListAsync(CancellationToken cancellation) =>
            SendAsync<List<PlanSummary>>(UnityWebRequest.Get(Url("/plans")), cancellation, QuickTimeoutSeconds);

        public Awaitable<SavedPlan> GetAsync(string id, CancellationToken cancellation) =>
            SendAsync<SavedPlan>(UnityWebRequest.Get(Url($"/plans/{id}")), cancellation);

        /// <summary>Starts reading the images on the server; poll the job with <see cref="JobAsync"/>.</summary>
        public Awaitable<ParseJob> StartJobAsync(ParseKind kind, IReadOnlyList<byte[]> jpegs, CancellationToken cancellation)
        {
            var form = new List<IMultipartFormSection> { new MultipartFormDataSection("kind", kind.ToString().ToLowerInvariant()) };
            for (var i = 0; i < jpegs.Count; i++)
                form.Add(new MultipartFormFileSection("images", jpegs[i], $"plan{i + 1}.jpg", "image/jpeg"));
            return SendAsync<ParseJob>(UnityWebRequest.Post(Url("/jobs"), form), cancellation);
        }

        public Awaitable<ParseJob> JobAsync(string id, CancellationToken cancellation) =>
            SendAsync<ParseJob>(UnityWebRequest.Get(Url($"/jobs/{id}")), cancellation, QuickTimeoutSeconds);

        /// <summary>Saves a plan that came with the app.</summary>
        public Awaitable<SavedPlan> SaveAsync(PlanResponse plan, string name, CancellationToken cancellation) =>
            SendAsync<SavedPlan>(Json("POST", "/plans", new SaveRequest { Spec = plan.Spec, Name = name }), cancellation);

        /// <summary>The conversations about a plan, the latest first.</summary>
        public Awaitable<List<ChatSummary>> ChatsAsync(string id, CancellationToken cancellation) =>
            SendAsync<List<ChatSummary>>(UnityWebRequest.Get(Url($"/plans/{id}/chats")), cancellation, QuickTimeoutSeconds);

        public Awaitable<Chat> ChatAsync(string id, string chat, CancellationToken cancellation) =>
            SendAsync<Chat>(UnityWebRequest.Get(Url($"/plans/{id}/chats/{chat}")), cancellation, QuickTimeoutSeconds);

        /// <summary>
        /// Says something to the assistant, in a new conversation when <paramref name="chat"/> is null. Returns only the message and the answer
        /// to follow with <see cref="AnswerAsync"/>.
        /// </summary>
        public Awaitable<Chat> SayAsync(string id, string chat, string text, int? level, string room, CancellationToken cancellation) =>
            SendAsync<Chat>(Json("POST", chat == null ? $"/plans/{id}/chats" : $"/plans/{id}/chats/{chat}",
                new MessageRequest { Text = text, Level = level, Room = room }), cancellation, QuickTimeoutSeconds);

        /// <summary>One answer of the assistant's, as far as it has got.</summary>
        public Awaitable<ChatMessage> AnswerAsync(string id, string chat, string message, CancellationToken cancellation) =>
            SendAsync<ChatMessage>(UnityWebRequest.Get(Url($"/plans/{id}/chats/{chat}/{message}")), cancellation, QuickTimeoutSeconds);

        public Awaitable<Chat> StopAsync(string id, string chat, CancellationToken cancellation) =>
            SendAsync<Chat>(Empty($"/plans/{id}/chats/{chat}/stop"), cancellation, QuickTimeoutSeconds);

        public async Awaitable DeleteChatAsync(string id, string chat, CancellationToken cancellation)
        {
            using var request = UnityWebRequest.Delete(Url($"/plans/{id}/chats/{chat}"));
            await SendRawAsync(request, cancellation, QuickTimeoutSeconds);
        }

        public Awaitable<VersionLog> VersionsAsync(string id, CancellationToken cancellation) =>
            SendAsync<VersionLog>(UnityWebRequest.Get(Url($"/plans/{id}/versions")), cancellation, QuickTimeoutSeconds);

        /// <summary>The plan as it was at one version, only to look at.</summary>
        public Awaitable<PlanResponse> VersionAsync(string id, int version, CancellationToken cancellation) =>
            SendAsync<PlanResponse>(UnityWebRequest.Get(Url($"/plans/{id}/versions/{version}")), cancellation);

        /// <summary>Makes a version the one on show again. The others are kept.</summary>
        public Awaitable<SavedPlan> RestoreAsync(string id, int version, CancellationToken cancellation) =>
            SendAsync<SavedPlan>(Empty($"/plans/{id}/versions/{version}/restore"), cancellation, QuickTimeoutSeconds);

        /// <summary>Goes back to the version the current one was made from.</summary>
        public Awaitable<SavedPlan> UndoAsync(string id, CancellationToken cancellation) =>
            SendAsync<SavedPlan>(Empty($"/plans/{id}/undo"), cancellation, QuickTimeoutSeconds);

        /// <summary>How the plan fares by Vastu, if it is known which way it lies.</summary>
        public Awaitable<VastuReport> VastuAsync(string id, CancellationToken cancellation) =>
            SendAsync<VastuReport>(UnityWebRequest.Get(Url($"/plans/{id}/vastu")), cancellation, QuickTimeoutSeconds);

        /// <summary>Notes which way a home lies, and says how it fares.</summary>
        public Awaitable<VastuReport> OrientAsync(string id, Orientation orientation, CancellationToken cancellation) =>
            SendAsync<VastuReport>(Json("PUT", $"/plans/{id}/orientation", orientation), cancellation, QuickTimeoutSeconds);

        public Awaitable<List<City>> CitiesAsync(CancellationToken cancellation) =>
            SendAsync<List<City>>(UnityWebRequest.Get(Url("/cities")), cancellation, QuickTimeoutSeconds);

        /// <summary>The sun over a plan on a day.</summary>
        public Awaitable<SunReport> SunlightAsync(string id, DateTime day, CancellationToken cancellation) =>
            SendAsync<SunReport>(UnityWebRequest.Get(Url($"/plans/{id}/sunlight?on={day:yyyy-MM-dd}")), cancellation, QuickTimeoutSeconds);

        /// <summary>Notes which city a home stands in, and gives the sun over it there.</summary>
        public Awaitable<SunReport> SettleAsync(string id, string city, DateTime day, CancellationToken cancellation) =>
            SendAsync<SunReport>(Json("PUT", $"/plans/{id}/city?on={day:yyyy-MM-dd}", new CityChoice { City = city }), cancellation, QuickTimeoutSeconds);

        /// <summary>The photos made of a plan, the latest first, with one in the making among them.</summary>
        public Awaitable<List<Photo>> PhotosAsync(string id, CancellationToken cancellation) =>
            SendAsync<List<Photo>>(UnityWebRequest.Get(Url($"/plans/{id}/photos")), cancellation, QuickTimeoutSeconds);

        /// <summary>Has a photo made from a view of the plan's model, which costs money; follow it with <see cref="PhotoAsync"/>.</summary>
        public Awaitable<Photo> TakePhotoAsync(string id, PhotoRequest wanted, byte[] jpeg, CancellationToken cancellation)
        {
            var form = new List<IMultipartFormSection> { new MultipartFormFileSection("image", jpeg, "view.jpg", "image/jpeg") };
            foreach (var field in JObject.Parse(PlanJson.Serialize(wanted)).Properties())
            {
                if (field.Value.Type != JTokenType.Null)
                    form.Add(new MultipartFormDataSection(field.Name, field.Value.ToString()));
            }
            return SendAsync<Photo>(UnityWebRequest.Post(Url($"/plans/{id}/photos"), form), cancellation, ImageTimeoutSeconds);
        }

        /// <summary>One photo, as far as it has got.</summary>
        public Awaitable<Photo> PhotoAsync(string id, string photo, CancellationToken cancellation) =>
            SendAsync<Photo>(UnityWebRequest.Get(Url($"/plans/{id}/photos/{photo}")), cancellation, QuickTimeoutSeconds);

        public Awaitable<Texture2D> PhotoImageAsync(string id, string photo, CancellationToken cancellation) =>
            PictureAsync($"/plans/{id}/photos/{photo}/image", cancellation, readable: true);

        /// <summary>The view of the model that a photo was made from.</summary>
        public Awaitable<Texture2D> PhotoSourceAsync(string id, string photo, CancellationToken cancellation) =>
            PictureAsync($"/plans/{id}/photos/{photo}/view", cancellation, readable: true);

        public async Awaitable DeletePhotoAsync(string id, string photo, CancellationToken cancellation)
        {
            using var request = UnityWebRequest.Delete(Url($"/plans/{id}/photos/{photo}"));
            await SendRawAsync(request, cancellation, QuickTimeoutSeconds);
        }

        /// <summary>Asks the server to suggest furniture for the empty rooms of a level, or of every level.</summary>
        public Awaitable<SavedPlan> FurnishAsync(string id, int? level, CancellationToken cancellation) =>
            SendAsync<SavedPlan>(Json("POST", $"/plans/{id}/furnish", new FurnishRequest { Level = level }), cancellation);

        public Awaitable<SavedPlan> RemoveSuggestionsAsync(string id, CancellationToken cancellation)
        {
            var request = UnityWebRequest.Delete(Url($"/plans/{id}/suggestions"));
            request.downloadHandler = new DownloadHandlerBuffer();
            return SendAsync<SavedPlan>(request, cancellation, QuickTimeoutSeconds);
        }

        public Awaitable<SavedPlan> RenameAsync(string id, string name, CancellationToken cancellation) =>
            SendAsync<SavedPlan>(Json("PATCH", $"/plans/{id}", new RenameRequest { Name = name }), cancellation, QuickTimeoutSeconds);

        public async Awaitable DeleteAsync(string id, CancellationToken cancellation)
        {
            using var request = UnityWebRequest.Delete(Url($"/plans/{id}"));
            await SendRawAsync(request, cancellation, QuickTimeoutSeconds);
        }

        public async Awaitable<Texture2D> ThumbnailAsync(string id, CancellationToken cancellation)
        {
            using var request = UnityWebRequestTexture.GetTexture(Url($"/plans/{id}/thumbnail"));
            await SendRawAsync(request, cancellation, QuickTimeoutSeconds);
            return DownloadHandlerTexture.GetContent(request);
        }

        /// <summary>The drawing a plan was read from. A level asks for its own photo, where each was photographed separately.</summary>
        public Awaitable<Texture2D> ImageAsync(string id, int? level, CancellationToken cancellation) =>
            PictureAsync($"/plans/{id}/image{(level is { } index ? $"?level={index}" : "")}", cancellation);

        async Awaitable<Texture2D> PictureAsync(string path, CancellationToken cancellation, bool readable = false)
        {
            var sharpWhenSmall = new DownloadedTextureParams { readable = readable, mipmapChain = true, linearColorSpace = false };
            using var request = UnityWebRequestTexture.GetTexture(Url(path), sharpWhenSmall);
            await SendRawAsync(request, cancellation, ImageTimeoutSeconds);
            var texture = DownloadHandlerTexture.GetContent(request);
            texture.filterMode = FilterMode.Trilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        UnityWebRequest Empty(string path) => UnityWebRequest.Post(Url(path), "", "application/json");

        UnityWebRequest Json(string method, string path, object body)
        {
            var request = new UnityWebRequest(Url(path), method)
            {
                uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(PlanJson.Serialize(body))),
                downloadHandler = new DownloadHandlerBuffer(),
            };
            request.SetRequestHeader("Content-Type", "application/json");
            return request;
        }

        async Awaitable<T> SendAsync<T>(UnityWebRequest request, CancellationToken cancellation, int timeout = 0)
        {
            using (request)
            {
                await SendRawAsync(request, cancellation, timeout);
                return PlanJson.Deserialize<T>(request.downloadHandler.text);
            }
        }

        async Awaitable SendRawAsync(UnityWebRequest request, CancellationToken cancellation, int timeout)
        {
            request.timeout = timeout > 0 ? timeout : settings.TimeoutSeconds;
            using (cancellation.Register(request.Abort))
                await request.SendWebRequest();

            cancellation.ThrowIfCancellationRequested();
            if (request.result != UnityWebRequest.Result.Success)
                throw new PlanApiException(DescribeFailure(request));
        }

        static string DescribeFailure(UnityWebRequest request)
        {
            if (request.result == UnityWebRequest.Result.ConnectionError)
                return $"Couldn't reach the server at {request.uri.GetLeftPart(UriPartial.Authority)}. " +
                       "Check that it's running and on the same Wi-Fi.";

            return ServerDetail(request.downloadHandler?.text) ?? $"Server error ({request.responseCode}).";
        }

        static string ServerDetail(string body)
        {
            if (string.IsNullOrEmpty(body))
                return null;
            try
            {
                return JObject.Parse(body)["detail"] is JValue { Type: JTokenType.String } detail
                    ? detail.ToString()
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
