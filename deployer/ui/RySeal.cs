using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

public static class RySeal
{
	public sealed class Info
	{
		public string Conf;

		public int FileCount;

		public long PlainSize;
	}

	private sealed class Header
	{
		public byte[] Prefix;

		public int Iter;

		public byte[] Salt;

		public byte[] Iv;

		public byte[] Mac;
	}

	private const int Iterations = 120000;

	private const int HeaderSize = 76;

	private const int PrefixSize = 44;

	// [PUBLIC SOURCE SNAPSHOT] Production key material was removed from this file.
	// The original RySeal implementation is intentionally not part of the public source.
	// Do not commit real key material here.

	private static readonly byte[] Magic = new byte[8] { 82, 89, 83, 69, 65, 76, 48, 49 };

	private static byte[] Master()
	{
		throw new NotSupportedException("RySeal key material is not part of this public source snapshot.");
	}

	public static bool IsSealed(string path)
	{
		try
		{
			if (!File.Exists(path))
			{
				return false;
			}
			using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
			if (fileStream.Length < 76)
			{
				return false;
			}
			byte[] array = new byte[8];
			if (fileStream.Read(array, 0, 8) != 8)
			{
				return false;
			}
			for (int i = 0; i < 8; i++)
			{
				if (array[i] != Magic[i])
				{
					return false;
				}
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static bool Same(byte[] a, byte[] b)
	{
		if (a == null || b == null || a.Length != b.Length)
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < a.Length; i++)
		{
			num |= a[i] ^ b[i];
		}
		return num == 0;
	}

	private static void ReadExact(Stream s, byte[] buf, int count)
	{
		int num;
		for (int i = 0; i < count; i += num)
		{
			num = s.Read(buf, i, count - i);
			if (num <= 0)
			{
				throw new InvalidDataException("部署包不完整。");
			}
		}
	}

	private static byte[] Rnd(int n)
	{
		byte[] array = new byte[n];
		using RNGCryptoServiceProvider rNGCryptoServiceProvider = new RNGCryptoServiceProvider();
		rNGCryptoServiceProvider.GetBytes(array);
		return array;
	}

	private static byte[] Derive(byte[] salt, int iter)
	{
		using Rfc2898DeriveBytes rfc2898DeriveBytes = new Rfc2898DeriveBytes(Master(), salt, iter, HashAlgorithmName.SHA256);
		return rfc2898DeriveBytes.GetBytes(64);
	}

	private static Header ReadHeader(Stream fs)
	{
		byte[] array = new byte[76];
		ReadExact(fs, array, 76);
		for (int i = 0; i < 8; i++)
		{
			if (array[i] != Magic[i])
			{
				throw new InvalidDataException("不是 RyanOS 部署包。");
			}
		}
		Header header = new Header();
		header.Prefix = new byte[44];
		Array.Copy(array, 0, header.Prefix, 0, 44);
		header.Iter = BitConverter.ToInt32(array, 8);
		if (header.Iter < 1000 || header.Iter > 4000000)
		{
			throw new InvalidDataException("部署包头已损坏。");
		}
		header.Salt = new byte[16];
		Array.Copy(array, 12, header.Salt, 0, 16);
		header.Iv = new byte[16];
		Array.Copy(array, 28, header.Iv, 0, 16);
		header.Mac = new byte[32];
		Array.Copy(array, 44, header.Mac, 0, 32);
		return header;
	}

	private static byte[] Decrypt(string path)
	{
		using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		Header header = ReadHeader(fileStream);
		long num = fileStream.Length - 76;
		if (num <= 0 || num > int.MaxValue)
		{
			throw new InvalidDataException("部署包大小异常。");
		}
		byte[] array = new byte[num];
		ReadExact(fileStream, array, (int)num);
		byte[] sourceArray = Derive(header.Salt, header.Iter);
		byte[] array2 = new byte[32];
		byte[] array3 = new byte[32];
		Array.Copy(sourceArray, 0, array2, 0, 32);
		Array.Copy(sourceArray, 32, array3, 0, 32);
		byte[] hash;
		using (HMACSHA256 hMACSHA = new HMACSHA256(array3))
		{
			hMACSHA.TransformBlock(header.Prefix, 0, header.Prefix.Length, null, 0);
			hMACSHA.TransformFinalBlock(array, 0, array.Length);
			hash = hMACSHA.Hash;
		}
		if (!Same(hash, header.Mac))
		{
			throw new CryptographicException("部署包校验失败：文件被修改过，或不是本程序生成的包。");
		}
		using Aes aes = Aes.Create();
		aes.KeySize = 256;
		aes.Mode = CipherMode.CBC;
		aes.Padding = PaddingMode.PKCS7;
		aes.Key = array2;
		aes.IV = header.Iv;
		using ICryptoTransform cryptoTransform = aes.CreateDecryptor();
		return cryptoTransform.TransformFinalBlock(array, 0, array.Length);
	}

	public static Info Inspect(string path)
	{
		byte[] array = Decrypt(path);
		Info info = new Info();
		info.Conf = "";
		info.FileCount = 0;
		info.PlainSize = array.Length;
		Info info2 = info;
		using MemoryStream stream = new MemoryStream(array);
		using ZipArchive zipArchive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		foreach (ZipArchiveEntry entry in zipArchive.Entries)
		{
			if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
			{
				continue;
			}
			info2.FileCount++;
			if (info2.Conf.Length == 0 && string.Equals(entry.FullName, "playbook.conf", StringComparison.OrdinalIgnoreCase))
			{
				using StreamReader streamReader = new StreamReader(entry.Open(), Encoding.UTF8);
				info2.Conf = streamReader.ReadToEnd();
			}
		}
		return info2;
	}

	public static int ExtractTo(string path, string dir)
	{
		byte[] buffer = Decrypt(path);
		Directory.CreateDirectory(dir);
		int num = 0;
		using MemoryStream stream = new MemoryStream(buffer);
		using ZipArchive zipArchive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
		foreach (ZipArchiveEntry entry in zipArchive.Entries)
		{
			if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
			{
				continue;
			}
			string text = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
			if (Path.IsPathRooted(text))
			{
				continue;
			}
			string[] array = text.Split(Path.DirectorySeparatorChar);
			bool flag = false;
			string[] array2 = array;
			foreach (string text2 in array2)
			{
				if (text2 == "..")
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				continue;
			}
			string path2 = Path.Combine(dir, text);
			string directoryName = Path.GetDirectoryName(path2);
			if (!string.IsNullOrEmpty(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			using (Stream stream2 = entry.Open())
			{
				using FileStream destination = new FileStream(path2, FileMode.Create, FileAccess.Write);
				stream2.CopyTo(destination);
			}
			num++;
		}
		return num;
	}

	public static void Pack(string sourceDir, string outFile)
	{
		string text = Path.Combine(Path.GetTempPath(), "ryseal_" + Guid.NewGuid().ToString("N") + ".zip");
		try
		{
			ZipFile.CreateFromDirectory(sourceDir, text, CompressionLevel.Optimal, includeBaseDirectory: false, Encoding.UTF8);
			byte[] plain = File.ReadAllBytes(text);
			File.WriteAllBytes(outFile, Seal(plain));
		}
		finally
		{
			try
			{
				File.Delete(text);
			}
			catch
			{
			}
		}
	}

	public static byte[] Seal(byte[] plain)
	{
		byte[] array = Rnd(16);
		byte[] array2 = Rnd(16);
		int num = 120000;
		byte[] sourceArray = Derive(array, num);
		byte[] array3 = new byte[32];
		byte[] array4 = new byte[32];
		Array.Copy(sourceArray, 0, array3, 0, 32);
		Array.Copy(sourceArray, 32, array4, 0, 32);
		byte[] array5 = new byte[44];
		Array.Copy(Magic, 0, array5, 0, 8);
		Array.Copy(BitConverter.GetBytes(num), 0, array5, 8, 4);
		Array.Copy(array, 0, array5, 12, 16);
		Array.Copy(array2, 0, array5, 28, 16);
		byte[] array6;
		using (Aes aes = Aes.Create())
		{
			aes.KeySize = 256;
			aes.Mode = CipherMode.CBC;
			aes.Padding = PaddingMode.PKCS7;
			aes.Key = array3;
			aes.IV = array2;
			using ICryptoTransform cryptoTransform = aes.CreateEncryptor();
			array6 = cryptoTransform.TransformFinalBlock(plain, 0, plain.Length);
		}
		byte[] hash;
		using (HMACSHA256 hMACSHA = new HMACSHA256(array4))
		{
			hMACSHA.TransformBlock(array5, 0, array5.Length, null, 0);
			hMACSHA.TransformFinalBlock(array6, 0, array6.Length);
			hash = hMACSHA.Hash;
		}
		byte[] array7 = new byte[76 + array6.Length];
		Array.Copy(array5, 0, array7, 0, 44);
		Array.Copy(hash, 0, array7, 44, 32);
		Array.Copy(array6, 0, array7, 76, array6.Length);
		return array7;
	}

	public static string LegacyPw()
	{
		throw new NotSupportedException("Legacy credential is not part of this public source snapshot.");
	}
}
