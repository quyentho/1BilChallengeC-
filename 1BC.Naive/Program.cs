// See https://aka.ms/new-console-template for more information


// Read csv file from one level up
using System.Diagnostics;
using System.Text;

var stopwatch = Stopwatch.StartNew();  // Start timing


string filePath = @"C:\Users\PC\Documents\Codes\1BChallenge\weather_stations.csv";

#region FileStream
// Dictionary<buffArray, double>
SortedDictionary<byte[], double[]> dataDict = new SortedDictionary<byte[], double[]>(new BinaryArrayComparer());

byte semicolon = (byte)';';

var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
byte[] buffer = new byte[1024];  // Read in chunks
int bytesRead;
byte[] tempLineBuffer = new byte[1024];
int tempLineIndex = 0;
while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0)
{
    // read until ";" character
    int i = 0;

    while (i < bytesRead)
    {
        tempLineBuffer[tempLineIndex++] = buffer[i];
        if (buffer[i] == semicolon)
        {
            // Seoul;37.5600\nABCSOMETHING
            //      ^
            var semicolonIndex = tempLineIndex - 1;

            while (i < bytesRead && buffer[i] != '\n' && buffer[i] != '\r')
            {
                i++;

                if (i == bytesRead)
                {
                    // we reached the end of the buffer, but the line might not be complete
                    // we need to break out and read more data
                    break;
                }

                tempLineBuffer[tempLineIndex++] = buffer[i];
            }

            RecordTemperatureMetrics(dataDict, tempLineBuffer, tempLineIndex, semicolonIndex);

            // the line ended so we reset the tempLineIndex
            tempLineIndex = 0;
        }
        ++i;
    }
}

if (tempLineIndex > 0)
{
    // Process any remaining data in tempLineBuffer
    RecordTemperatureMetrics(dataDict, tempLineBuffer, tempLineIndex, Array.IndexOf(tempLineBuffer, semicolon));
}

var sb = new StringBuilder();
sb.Append("{");
bool first = true;
foreach (var kvp in dataDict)
{
    if (!first) sb.Append(", ");
    var city = Encoding.UTF8.GetString(kvp.Key);
    var temps = kvp.Value;
    var avgTemp = temps[2] / temps[3];
    sb.Append($"{city}={temps[0]:F1}/{avgTemp:F1}/{temps[1]:F1}");
    first = false;
}
sb.Append("}");
Console.Write(sb.ToString());
#endregion

stopwatch.Stop();  // Stop timing
var elapsed = stopwatch.Elapsed;

Console.WriteLine();
Console.WriteLine($"Done in {elapsed.TotalSeconds:F2} s");

static void RecordTemperatureMetrics(SortedDictionary<byte[], double[]> dataDict, byte[] tempLineBuffer, int tempLineIndex, int semicolonIndex)
{
    Span<byte> tempLineSpan = tempLineBuffer.AsSpan();
    var tempStr = Encoding.UTF8.GetString(tempLineSpan.Slice(semicolonIndex + 1, tempLineIndex - semicolonIndex - 1));

    if (double.TryParse(tempStr, out double temperature))
    {
        var cityBytes = tempLineSpan.Slice(0, semicolonIndex).ToArray();
        if (!dataDict.ContainsKey(cityBytes))
        {
            dataDict[cityBytes] = [temperature, temperature, temperature, 1];
        }
        else
        {
            dataDict[cityBytes][0] = Math.Min(dataDict[cityBytes][0], temperature);
            dataDict[cityBytes][1] = Math.Max(dataDict[cityBytes][1], temperature);
            dataDict[cityBytes][2] += temperature;
            dataDict[cityBytes][3]++;
        }
    }
}

public class BinaryArrayComparer : IComparer<byte[]>
{
    public int Compare(byte[] x, byte[] y)
    {
        string strX = Encoding.UTF8.GetString(x);
        string strY = Encoding.UTF8.GetString(y);
        return string.Compare(strX, strY, StringComparison.Ordinal);
    }
}
