using Atlas.Template.Core.Options;
using Atlas.Template.Services.Storage;
using System;

namespace Atlas.Template.UnitTests.Storage
{
    public class S3ClientFactoryTests
    {
        [Fact]
        public void GetClient_ReusesOneClientPerVendor()
        {
            var factory = new S3ClientFactory();
            var connection = Connection();

            var first = factory.GetClient("Backblaze", connection);
            var second = factory.GetClient("backblaze", connection);

            Assert.Same(first, second);
        }

        [Fact]
        public void GetClient_CreatesSeparateClientsPerVendor()
        {
            var factory = new S3ClientFactory();
            var connection = Connection();

            var backblaze = factory.GetClient("Backblaze", connection);
            var idrive = factory.GetClient("Idrive", connection);

            Assert.NotSame(backblaze, idrive);
        }

        [Fact]
        public void GetClient_AppliesCustomServiceUrl()
        {
            var factory = new S3ClientFactory();

            var client = factory.GetClient("Backblaze", Connection());

            Assert.Equal("https://s3.us-west-004.backblazeb2.com", client.Config.ServiceURL.TrimEnd('/'));
        }

        [Fact]
        public void GetClient_RequiresRegion()
        {
            var factory = new S3ClientFactory();
            var connection = Connection();
            connection.Region = string.Empty;

            Assert.Throws<InvalidOperationException>(() => factory.GetClient("Backblaze", connection));
        }

        private static S3ConnectionOptions Connection()
            => new()
            {
                Region = "us-west-004",
                ServiceUrl = "https://s3.us-west-004.backblazeb2.com",
                AccessKey = "access",
                SecretKey = "secret"
            };
    }
}
