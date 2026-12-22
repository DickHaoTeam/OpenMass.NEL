using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class ExperimentCodec
{
    public static Experiment ReadExperiment(this IByteBuffer buffer)
    {
        var name = buffer.ReadString();
        var enabled = buffer.ReadBoolean();
        return new Experiment
        {
            Name = name,
            Enabled = enabled
        };
    }

    public static void WriteExperiment(this IByteBuffer buffer, Experiment experiment)
    {
        buffer.WriteString(experiment.Name);
        buffer.WriteBoolean(experiment.Enabled);
    }
}
