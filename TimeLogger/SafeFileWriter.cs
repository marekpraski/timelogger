using System.IO;

namespace TimeLogger
{
	/// <summary>
	/// bezpieczny zapis plików z danymi programu
	/// </summary>
	internal static class SafeFileWriter
	{
		/// <summary>
		/// zapisuje najpierw do pliku tymczasowego i dopiero potem podmienia;
		/// poprzednia wersja zostaje w pliku .bak
		/// </summary>
		internal static void writeWithBackup(string fileName, string content)
		{
			string tempFileName = fileName + ".tmp";
			writeToDisk(tempFileName, content);
			if (File.Exists(fileName))
				File.Replace(tempFileName, fileName, fileName + ".bak");
			else
				File.Move(tempFileName, fileName);
		}

		/// <summary>
		/// wymusza fizyczny zapis na dysk przed podmianą plików
		/// </summary>
		private static void writeToDisk(string fileName, string content)
		{
			using (FileStream stream = new FileStream(fileName, FileMode.Create))
			using (StreamWriter writer = new StreamWriter(stream))
			{
				writer.Write(content);
				writer.Flush();
				stream.Flush(true);
			}
		}
	}
}
