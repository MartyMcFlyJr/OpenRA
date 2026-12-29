#region Copyright & License Information
/*
 * Copyright (c) The OpenRA Developers and Contributors
 * This file is part of OpenRA, which is free software. It is made
 * available to you under the terms of the GNU General Public License
 * as published by the Free Software Foundation, either version 3 of
 * the License, or (at your option) any later version. For more
 * information, see COPYING.
 */
#endregion

using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenRA.FileSystem;

namespace OpenRA.Test
{
	[TestFixture]
	sealed class HeadlessReportLanguageTest
	{
		sealed class MemoryPackage : IReadOnlyPackage
		{
			readonly Dictionary<string, byte[]> files;

			public MemoryPackage(Dictionary<string, string> files)
			{
				this.files = files.ToDictionary(kv => kv.Key, kv => System.Text.Encoding.UTF8.GetBytes(kv.Value));
			}

			public string Name => "memory";
			public IEnumerable<string> Contents => files.Keys;
			public Stream GetStream(string filename) => files.TryGetValue(filename, out var bytes) ? new MemoryStream(bytes) : null;
			public bool Contains(string filename) => files.ContainsKey(filename);
			public IReadOnlyPackage OpenPackage(string filename, FileSystem.FileSystem context) => null;
			public void Dispose() { }
		}

		static Manifest CreateManifestWithGerman()
		{
			var modYaml = @"
Metadata:
	Title: Test
	Version: 1
FileSystem: DefaultFileSystem
	Packages:
LoadScreen: BlankLoadScreen
MapGrid:
	Type: Rectangular
SoundFormats: Wav
SpriteFormats: PngSheet
FluentCulture: en
FluentCultureName: English
FluentMessages:
	en.ftl
FluentTranslations:
	de:
		Name: Deutsch
		Files:
			de.ftl
";
			var pkg = new MemoryPackage(new Dictionary<string, string>
			{
				["mod.yaml"] = modYaml,
				["en.ftl"] = "only-in-en = English fallback\nshared-key = English\n",
				["de.ftl"] = "shared-key = Deutsch\n",
			});
			return new Manifest("test", pkg);
		}

		[TestCase("", "en", TestName = "Empty requested language resolves to mod source culture.")]
		[TestCase("en", "en", TestName = "English requested language resolves to en.")]
		[TestCase("de", "de", TestName = "Available German translation resolves to de.")]
		[TestCase("DE", "de", TestName = "Language resolution is case-insensitive.")]
		[TestCase("fr", "en", TestName = "Unavailable language falls back to mod source culture.")]
		public void ResolveLanguageMatchesRuntimeResolution(string requested, string expected)
		{
			var manifest = CreateManifestWithGerman();
			Assert.That(HeadlessReportWriter.ResolveLanguage(manifest, requested), Is.EqualTo(expected));
		}

		[TestCase(TestName = "Single missing German message falls back to English without changing reported language.")]
		public void MissingSingleGermanKeyDoesNotChangeReportedLanguage()
		{
			var manifest = CreateManifestWithGerman();
			var fs = new FileSystem.FileSystem("test", new Dictionary<string, Manifest>(), []);
			fs.Mount(manifest.Package);
			FluentProvider.Initialize(manifest, fs, "de");

			Assert.That(FluentProvider.GetMessage("shared-key"), Is.EqualTo("Deutsch"));
			Assert.That(FluentProvider.GetMessage("only-in-en"), Is.EqualTo("English fallback"));
			Assert.That(HeadlessReportWriter.ResolveLanguage(manifest, "de"), Is.EqualTo("de"));
		}

		[TestCase(TestName = "Early error before mod/language initialization writes empty Language and preserves original ErrorMessage.")]
		public void EarlyErrorBeforeInitializationPreservesOriginalError()
		{
			Assert.That(HeadlessReportWriter.ResolveLanguage(null, "de"), Is.EqualTo(""));

			var tempPath = Path.Combine(Path.GetTempPath(), $"openra-early-error-{System.Guid.NewGuid():N}.yaml");
			try
			{
				HeadlessReportWriter.Write(tempPath, "Error", "Error", "Early startup failure before mod init", 0.0, 0.0);
				var report = MiniYaml.FromFile(tempPath).ToDictionary(n => n.Key, n => n.Value.Value ?? "");

				Assert.That(report["Status"], Is.EqualTo("Error"));
				Assert.That(report["EndReason"], Is.EqualTo("Error"));
				Assert.That(report["ErrorMessage"], Is.EqualTo("Early startup failure before mod init"));
				Assert.That(report["Language"], Is.EqualTo(""));
			}
			finally
			{
				if (File.Exists(tempPath))
					File.Delete(tempPath);
			}
		}
	}
}
