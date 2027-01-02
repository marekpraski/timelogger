using System;
using System.Collections.Generic;
using System.Text;
using System.IO;

namespace TimeLogger
{
    public class TaskLogManager
    {
		private readonly string tasksFileName = "taskLoggerLog.csv";
		private string taskStatisticsFileName;
		
		public TaskLogManager()
		{			
		}

		public TaskLogManager(string taskStatisticsFileName)
		{
			this.taskStatisticsFileName = taskStatisticsFileName;
		}

		/// <summary>
		/// czyta cały plik log, zwraca słownik w którym kluczem jest data
		/// </summary>
		internal Dictionary<string, List<TaskLogItem>> readTasksLog()
		{
			Dictionary<string, List<TaskLogItem>> taskLogs = new Dictionary<string, List<TaskLogItem>>();
			if (!File.Exists(tasksFileName))
				return null;
			string[] s = File.ReadAllLines(tasksFileName);
			for (int i = 1; i < s.Length; i++)	//pierwszy wiersz zawiera nagłówek
			{
				TaskLogItem item = new TaskLogItem(s[i]);
				if (taskLogs.ContainsKey(item.date))
					taskLogs[item.date].Add(item);
				else
				{
					List<TaskLogItem> l = new List<TaskLogItem>();
					l.Add(item);
					taskLogs.Add(item.date, l);
				}
			}
			return taskLogs;
		}

		internal void saveTaskLogs(LogType logType, List<Dictionary<string, List<TaskLogItem>>> taskLogDics)
		{
			StringBuilder sb = createCsvBuilder(logType);
			if (logType == LogType.Detailed)
				appendEntriesByDate(logType, taskLogDics, sb);
			else
				appendEntriesByGroupTask(logType, taskLogDics, sb);
			writeCsvFile(logType, sb);
		}

		/// <summary>
		/// zapisuje logi po kolei według dat z listy, bez grupowania i sum
		/// </summary>
		internal void saveTaskLogsSortedByDate(LogType logType, List<Dictionary<string, List<TaskLogItem>>> taskLogDics)
		{
			StringBuilder sb = createCsvBuilder(logType);
			appendEntriesByDate(logType, taskLogDics, sb);
			writeCsvFile(logType, sb);
		}

		private StringBuilder createCsvBuilder(LogType logType)
		{
			StringBuilder sb = new StringBuilder();
			sb.AppendLine(getCsvFileHeader(logType));
			return sb;
		}

		private void writeCsvFile(LogType logType, StringBuilder sb)
		{
			if (logType == LogType.Detailed)
				SafeFileWriter.writeWithBackup(this.tasksFileName, sb.ToString());
			else
				writeReport(getLogFileName(logType), sb.ToString());
		}

		private void writeReport(string fileName, string content)
		{
			File.WriteAllText(fileName, content);
		}

		/// <summary>
		/// przyjmuje słownik, w którym kluczem jest data
		/// </summary>
		internal void saveTaskLogs(LogType logType, Dictionary<string, List<TaskLogItem>> taskLogs)
		{
			saveTaskLogs(logType, new List<Dictionary<string, List<TaskLogItem>>> { taskLogs });
		}

		/// <summary>
		/// zmienia nazwy grup w całym pliku log
		/// </summary>
		internal void renameGroups(List<Group> renamedGroups)
		{
			Dictionary<string, List<TaskLogItem>> dict = readTasksLog();
			for (int i = 0; i < renamedGroups.Count; i++)
			{
				renameGroupInLogs(renamedGroups[i], dict);
			}
			saveTaskLogs(LogType.Detailed, dict);
		}

		private void renameGroupInLogs(Group group, Dictionary<string, List<TaskLogItem>> dict)
		{
			foreach (string key in dict.Keys)
			{
				List<TaskLogItem> items = dict[key];
				for (int i = 0; i < items.Count; i++)
				{
					if (items[i].groupName == group.oldName)
						items[i].taskDefinitionItem.groupName = group.name;
				}
			}
		}

		private void appendEntriesByDate(LogType logType, List<Dictionary<string, List<TaskLogItem>>> taskLogDics, StringBuilder sb)
		{
			for (int k = 0; k < taskLogDics.Count; k++)
			{
				processOneDictionary(logType, taskLogDics[k], sb);
			}
		}

		#region zapis zagregowany, pogrupowany po grupie i zadaniu
		private void appendEntriesByGroupTask(LogType logType, List<Dictionary<string, List<TaskLogItem>>> taskLogDics, StringBuilder sb)
		{
			SortedDictionary<string, SortedDictionary<string, List<TaskLogItem>>> groups = groupByGroupTask(taskLogDics);
			foreach (string groupName in groups.Keys)
			{
				appendGroup(logType, groupName, groups[groupName], sb);
			}
		}

		/// <summary>
		/// zapisuje podgrupy jednej grupy, a na końcu wiersz z sumą czasu całej grupy
		/// </summary>
		private void appendGroup(LogType logType, string groupName, SortedDictionary<string, List<TaskLogItem>> tasks, StringBuilder sb)
		{
			int groupMinutes = 0;
			foreach (List<TaskLogItem> items in tasks.Values)
			{
				appendSubgroup(logType, items, sb);
				groupMinutes += getTotalMinutes(items);
			}
			sb.AppendLine(getSumEntry(groupName, "", groupMinutes));
			sb.AppendLine();  //pusty wiersz oddziela grupy
		}

		/// <summary>
		/// kluczem zewnętrznym jest nazwa grupy, wewnętrznym nazwa zadania;
		/// kolejność logów w podgrupie jest taka jak kolejność dat na wejściu
		/// </summary>
		private SortedDictionary<string, SortedDictionary<string, List<TaskLogItem>>> groupByGroupTask(List<Dictionary<string, List<TaskLogItem>>> taskLogDics)
		{
			SortedDictionary<string, SortedDictionary<string, List<TaskLogItem>>> groups = new SortedDictionary<string, SortedDictionary<string, List<TaskLogItem>>>();
			for (int k = 0; k < taskLogDics.Count; k++)
			{
				foreach (List<TaskLogItem> items in taskLogDics[k].Values)
				{
					addToGroups(groups, items);
				}
			}
			return groups;
		}

		private void addToGroups(SortedDictionary<string, SortedDictionary<string, List<TaskLogItem>>> groups, List<TaskLogItem> items)
		{
			for (int i = 0; i < items.Count; i++)
			{
				TaskLogItem item = items[i];
				if (!groups.ContainsKey(item.groupName))
					groups.Add(item.groupName, new SortedDictionary<string, List<TaskLogItem>>());
				if (!groups[item.groupName].ContainsKey(item.description))
					groups[item.groupName].Add(item.description, new List<TaskLogItem>());
				groups[item.groupName][item.description].Add(item);
			}
		}

		/// <summary>
		/// zapisuje logi jednej podgrupy, a pod nimi wiersz z sumą czasu
		/// </summary>
		private void appendSubgroup(LogType logType, List<TaskLogItem> items, StringBuilder sb)
		{
			for (int i = 0; i < items.Count; i++)
			{
				sb.AppendLine(getLogEntry(items[i], logType));
			}
			sb.AppendLine(getSumEntry(items[0].groupName, items[0].description, getTotalMinutes(items)));
		}

		private int getTotalMinutes(List<TaskLogItem> items)
		{
			int totalMinutes = 0;
			for (int i = 0; i < items.Count; i++)
			{
				totalMinutes += items[i].aggregatedTimeInMinutes;
			}
			return totalMinutes;
		}

		/// <summary>
		/// kolumny zgodne z TaskLogItem.csvHeaderAggregate; dla sumy grupy nazwa zadania jest pusta
		/// </summary>
		private string getSumEntry(string groupName, string taskName, int totalMinutes)
		{
			return ";sum;" + groupName + ";" + taskName + ";" + TaskLogItem.formatHoursMinutes(totalMinutes) + ";" + totalMinutes + ";";
		}
		#endregion

		private void processOneDictionary(LogType logType, Dictionary<string, List<TaskLogItem>> taskLogs, StringBuilder sb)
		{
			foreach (string date in taskLogs.Keys)
			{
				List<TaskLogItem> l = taskLogs[date];
				for (int i = 0; i < l.Count; i++)
				{
					string entry = getLogEntry(l[i], logType);
					sb.AppendLine(entry);
				}
			}
		}

		private string getLogEntry(TaskLogItem logItem, LogType logType)
		{
			if (logType == LogType.Detailed)
				return logItem.toStringDetailed();

			return logItem.toStringAggregated(logType);
		}

		private string getCsvFileHeader(LogType logType)
		{
			if (logType == LogType.Detailed)
				return TaskLogItem.csvHeaderFull;
			else
				return TaskLogItem.csvHeaderAggregate;
		}

		private string getLogFileName(LogType logType)
		{
			if (logType == LogType.Detailed)
				return this.tasksFileName;
			if (String.IsNullOrEmpty(this.taskStatisticsFileName) && logType == LogType.AggregatedDaily)
				return "taskLoggerDailyAggregates.csv";
			if (String.IsNullOrEmpty(this.taskStatisticsFileName) && logType == LogType.AggregatedMonthly)
				return "taskLoggerMonthlyAggregates.csv";

			return this.taskStatisticsFileName;
		}

	}
}
