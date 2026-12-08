using Atlas.Template.Services.Storage;
using System;
using System.IO;

namespace Atlas.Template.UnitTests.Storage
{
    public class FileKeyBuilderTests
    {
        [Fact]
        public void CreateFileName_PreservesExtension_AndIsUnique()
        {
            var first = FileKeyBuilder.CreateFileName("Vacation Photo.JPG");
            var second = FileKeyBuilder.CreateFileName("Vacation Photo.JPG");

            Assert.EndsWith(".JPG", first);
            Assert.NotEqual(first, second);
        }

        [Fact]
        public void CreateFileName_FallsBack_WhenNameIsBlank()
        {
            var name = FileKeyBuilder.CreateFileName("   ");

            Assert.EndsWith("_file", name);
        }

        [Fact]
        public void Sanitize_RemovesPathAndInvalidCharacters()
        {
            var sanitized = FileKeyBuilder.Sanitize("..\\..\\evil name?.png");

            Assert.DoesNotContain("/", sanitized);
            Assert.DoesNotContain("\\", sanitized);
            Assert.DoesNotContain("?", sanitized);
            Assert.EndsWith(".png", sanitized);
        }

        [Fact]
        public void Sanitize_TruncatesLongBaseName()
        {
            var sanitized = FileKeyBuilder.Sanitize(new string('a', 500) + ".txt");
            var baseName = Path.GetFileNameWithoutExtension(sanitized);

            Assert.True(baseName.Length <= 80);
            Assert.EndsWith(".txt", sanitized);
        }

        [Fact]
        public void BuildKey_JoinsPrefixFolderAndFileName()
        {
            var key = FileKeyBuilder.BuildKey("uploads", "UserImages", "avatar.png");

            Assert.Equal("uploads/UserImages/avatar.png", key);
        }

        [Fact]
        public void BuildKey_NormalizesSeparatorsAndSkipsEmptySegments()
        {
            var key = FileKeyBuilder.BuildKey("/prefix/", "\\folder\\", "file.txt");

            Assert.Equal("prefix/folder/file.txt", key);
        }

        [Fact]
        public void BuildKey_OmitsMissingParts()
        {
            Assert.Equal("file.txt", FileKeyBuilder.BuildKey(null, null, "file.txt"));
        }
    }
}
