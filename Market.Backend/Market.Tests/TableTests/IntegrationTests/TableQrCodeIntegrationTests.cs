using Microsoft.Extensions.DependencyInjection;
using QRCoder;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Market.Tests.TableTests.IntegrationTests
{
    [Collection(IntegrationTestCollection.Name)]
    public sealed class TableQrCodeIntegrationTests(
    CustomWebApplicationFactory<Program> factory)
    {
        [Fact]
        public async Task GetQrCode_WithoutAuthentication_ReturnsUnauthorized()
        {
            using var client = factory.CreateClient();

            using var response = await client.GetAsync("/Tables/1/qr-code");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetQrCode_AsEmployee_ReturnsForbidden()
        {
            using var client = await factory.GetAuthenticatedClientAsync(
                CustomWebApplicationFactory<Program>.EmployeeEmail,
                CustomWebApplicationFactory<Program>.EmployeePassword);

            using var response = await client.GetAsync("/Tables/1/qr-code");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task GetQrCode_AsAdmin_ReturnsPngForTheRequestedTable()
        {
            using var client = await factory.GetAuthenticatedClientAsync();
            const int firstTableNumber = 91001;
            const int secondTableNumber = 91002;

            var firstId = await CreateTableAsync(client, firstTableNumber);
            var secondId = await CreateTableAsync(client, secondTableNumber);

            var firstToken = await ReadTableTokenAsync(firstId);
            var secondToken = await ReadTableTokenAsync(secondId);

            Assert.Matches("^[0-9A-Fa-f]{64}$", firstToken);
            Assert.Matches("^[0-9A-Fa-f]{64}$", secondToken);
            Assert.NotEqual(firstToken, secondToken);

            using var update = await client.PutAsJsonAsync(
                $"/Tables/{firstId}",
                new { TableNumber = firstTableNumber, IsEnabled = false });

            update.EnsureSuccessStatusCode();
            Assert.Equal(firstToken, await ReadTableTokenAsync(firstId));

            await AssertQrDownloadAsync(client, firstId, firstTableNumber, firstToken);
            await AssertQrDownloadAsync(client, secondId, secondTableNumber, secondToken);
        }

        private static async Task<int> CreateTableAsync(HttpClient client, int tableNumber)
        {
            using var response = await client.PostAsJsonAsync(
                "/Tables",
                new { TableNumber = tableNumber, IsEnabled = true });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            return body.GetProperty("id").GetInt32();
        }

        private async Task<string> ReadTableTokenAsync(int id)
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

            return await context.CafeTables
                .Where(table => table.Id == id)
                .Select(table => table.TableToken)
                .SingleAsync();
        }

        private static async Task AssertQrDownloadAsync(
            HttpClient client, int id, int tableNumber, string token)
        {
            using var response = await client.GetAsync($"/Tables/{id}/qr-code");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);

            var disposition = response.Content.Headers.ContentDisposition;
            Assert.Equal("attachment", disposition?.DispositionType);
            Assert.Equal(
                $"table-{tableNumber}.png",
                disposition?.FileNameStar ?? disposition?.FileName?.Trim('"'));

            var expectedUrl =
                $"{CustomWebApplicationFactory<Program>.FrontendBaseUrl}/table/{token}";

            using var qrData = QRCodeGenerator.GenerateQrCode(
                expectedUrl, QRCodeGenerator.ECCLevel.M);
            using var png = new PngByteQRCode(qrData);

            var actualBytes = await response.Content.ReadAsByteArrayAsync();
            Assert.Equal(png.GetGraphic(8), actualBytes);
        }
    }
}
