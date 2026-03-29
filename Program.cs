using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;

namespace TelemetryAnalysis
{
    
    public class TelemetryRecord
    {
        public DateTime Timestamp { get; set; }
        
        public required string MachineId { get; set; } 
        
        public double Temperature { get; set; }
        public double Vibration { get; set; }
        public double Current { get; set; }
    }

    public enum AlarmSeverity
    {
        Info,
        Warning,
        Critical
    }

    public class Alarm
    {
        public required string Message { get; set; }
        public AlarmSeverity Severity { get; set; }
        public required TelemetryRecord TriggeringRecord { get; set; }
    }

    public class AlarmEventArgs : EventArgs
    {
        public required Alarm AlarmData { get; set; }
    }

      public abstract class AlarmRule
    {
   
        public event EventHandler<AlarmEventArgs>? OnAlarmDetected;

        public abstract void CheckRule(TelemetryRecord record);

        protected void RaiseAlarm(Alarm alarm)
        {
            OnAlarmDetected?.Invoke(this, new AlarmEventArgs { AlarmData = alarm });
        }
    }

    
    public class HighTemperatureRule : AlarmRule
    {
        private readonly double _threshold;

        public HighTemperatureRule(double threshold = 80.0)
        {
            _threshold = threshold;
        }

        public override void CheckRule(TelemetryRecord record)
        {
            if (record.Temperature > _threshold)
            {
                RaiseAlarm(new Alarm
                {
                    Message = $"Kritická teplota: {record.Temperature}°C (Limit: {_threshold}°C)",
                    Severity = AlarmSeverity.Critical,
                    TriggeringRecord = record
                });
            }
        }
    }

    public class HighVibrationRule : AlarmRule
    {
        private readonly double _threshold;

        public HighVibrationRule(double threshold = 10.0)
        {
            _threshold = threshold;
        }

        public override void CheckRule(TelemetryRecord record)
        {
            if (record.Vibration > _threshold)
            {
                RaiseAlarm(new Alarm
                {
                    Message = $"Vysoké vibrace: {record.Vibration} (Limit: {_threshold})",
                    Severity = AlarmSeverity.Warning,
                    TriggeringRecord = record
                });
            }
        }
    }

    public class AlarmEngine
    {
        private readonly List<AlarmRule> _rules;

        public AlarmEngine()
        {
            _rules = new List<AlarmRule>();
        }

        public void AddRule(AlarmRule rule)
        {
            _rules.Add(rule);
        }

        public void ProcessRecord(TelemetryRecord record)
        {
            foreach (var rule in _rules)
            {
                rule.CheckRule(record);
            }
        }
    }

    class Program
    {
        static void Main()
        {
            var engine = new AlarmEngine();
            
            var tempRule = new HighTemperatureRule(80.0);
            var vibrationRule = new HighVibrationRule(10.0);

            tempRule.OnAlarmDetected += HandleAlarmEvent;
            vibrationRule.OnAlarmDetected += HandleAlarmEvent;

            engine.AddRule(tempRule);
            engine.AddRule(vibrationRule);

            Console.WriteLine("Spouštím simulaci telemetrie...");
            Console.WriteLine(new string('-', 50));

            string filePath = "telemetry.csv";

            if (!File.Exists(filePath))
            {
                Console.WriteLine($"Chyba: Soubor {filePath} nebyl nalezen.");
                return;
            }

            using StreamReader reader = new StreamReader(filePath);
            
           
            string? header = reader.ReadLine(); 

            while (!reader.EndOfStream)
            {
    
                string? line = reader.ReadLine();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string[] parts = line.Split(';');

                DateTime time = DateTime.Parse(parts[0]);
                string machineId = parts[1];
                double temperature = double.Parse(parts[2], CultureInfo.InvariantCulture);
                double vibration = double.Parse(parts[3], CultureInfo.InvariantCulture);
                double current = double.Parse(parts[4], CultureInfo.InvariantCulture);

                TelemetryRecord sample = new TelemetryRecord
                {
                    Timestamp = time,
                    MachineId = machineId,
                    Temperature = temperature,
                    Vibration = vibration,
                    Current = current
                };

                Console.WriteLine($"[{time:HH:mm:ss}] Zpracovávám vzorek {machineId}...");

                engine.ProcessRecord(sample);

                Thread.Sleep(200); 
            }

            Console.WriteLine(new string('-', 50));
            Console.WriteLine("Konec datového toku. Stiskněte Enter pro ukončení.");
            Console.ReadLine();
        }

  
        private static void HandleAlarmEvent(object? sender, AlarmEventArgs e)
        {
            var alarm = e.AlarmData;
            var record = alarm.TriggeringRecord;

            Console.ForegroundColor = alarm.Severity switch
            {
                AlarmSeverity.Warning => ConsoleColor.Yellow,
                AlarmSeverity.Critical => ConsoleColor.Red,
                AlarmSeverity.Info => ConsoleColor.Cyan,
                _ => ConsoleColor.White
            };

            Console.WriteLine($"   >>> [{alarm.Severity.ToString().ToUpper()}] Stroj {record.MachineId} hlásí: {alarm.Message}");
            Console.ResetColor();
        }
    }
}