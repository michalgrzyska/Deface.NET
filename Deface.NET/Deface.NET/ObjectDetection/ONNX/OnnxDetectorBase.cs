using Deface.NET.Configuration.MLHardware;
using Deface.NET.ObjectDetection.ONNX.Exceptions;
using Microsoft.ML.OnnxRuntime;
using System.Diagnostics.CodeAnalysis;

namespace Deface.NET.ObjectDetection.ONNX;

internal abstract class OnnxDetectorBase
{
    protected readonly IOnnxProvider _onnxProvider;
    protected readonly string _modelFile;
    protected readonly Settings _settings;

    public OnnxDetectorBase(IOnnxProvider onnxProvider, Settings settings, string modelFile)
    {
        _onnxProvider = onnxProvider;
        _modelFile = modelFile;
        _settings = settings;

        ValidateHardwareAvailability(settings);
    }

    private void ValidateHardwareAvailability(Settings settings)
    {
        try
        {
            switch (settings.Hardware.Type)
            {
                case HardwareType.CUDA:
                    if (!_onnxProvider.IsGpuAvailable())
                    {
                        throw new GpuUnavailableException();
                    }
                    break;
                case HardwareType.CPU:
                    if (!_onnxProvider.IsCpuAvailable())
                    {
                        throw new CpuUnavailableException();
                    }
                    break;
                default:
                    throw new NotImplementedException();
            }
        }
        catch (Exception e)
        when (e is GpuUnavailableException || e is GpuIdNotFoundException || e is CpuUnavailableException)
        {
            throw new InvalidOperationException(e.Message, e);
        }
    }

    protected InferenceSession GetInferenceSession()
    {
        try
        {
            using var options = _settings.Hardware.Type switch
            {
                HardwareType.CUDA => GetCudaSessionOptions(_settings.Hardware.GpuDeviceId!.Value),
                HardwareType.CPU => GetCpuSessionOptions(),

                _ => throw new NotImplementedException(),
            };

            return new(_modelFile, options);
        }
        catch (Exception e)
        when (e is GpuUnavailableException || e is GpuIdNotFoundException || e is CpuUnavailableException)
        {
            throw new InvalidOperationException(e.Message, e);
        }
    }

    [ExcludeFromCodeCoverage]
    private SessionOptions GetCudaSessionOptions(int gpuId)
    {
        if (!_onnxProvider.IsGpuAvailable())
        {
            throw new GpuUnavailableException();
        }

        var options = new SessionOptions
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            EnableMemoryPattern = true
        };

        try
        {
            options.AppendExecutionProvider_CUDA(gpuId);

            return options;
        }
        catch (InvalidOperationException)
        {
            options.Dispose();
            throw new GpuIdNotFoundException(gpuId);
        }
    }

    [ExcludeFromCodeCoverage]
    private SessionOptions GetCpuSessionOptions()
    {
        if (!_onnxProvider.IsCpuAvailable())
        {
            throw new CpuUnavailableException();
        }

        return new()
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            ExecutionMode = ExecutionMode.ORT_SEQUENTIAL,
            EnableMemoryPattern = true,
            EnableCpuMemArena = true,
            InterOpNumThreads = 1
        };
    }
}
