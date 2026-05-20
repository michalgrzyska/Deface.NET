using Deface.NET.Configuration.MLHardware;
using Deface.NET.ObjectDetection.ONNX.Exceptions;
using Microsoft.ML;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.Transforms.Onnx;
using System.Diagnostics.CodeAnalysis;

namespace Deface.NET.ObjectDetection.ONNX;

internal abstract class OnnxDetectorBase<TInput, TOutput> 
    where TInput : class 
    where TOutput : class
{
    protected readonly IOnnxProvider _onnxProvider;
    protected readonly MLContext _mlContext;
    protected readonly OnnxScoringEstimator _pipeline;

    protected readonly string[] _inputColumnNames;
    protected readonly string[] _outputColumnNames;
    protected readonly string _modelFile;
    protected readonly Settings _settings;

    public OnnxDetectorBase(IOnnxProvider onnxProvider, Settings settings, string modelFile)
    {
        _onnxProvider = onnxProvider;
        _modelFile = modelFile;
        _settings = settings;

        _inputColumnNames = ColumnNameHelper.GetColumnNamesFrom<TInput>();
        _outputColumnNames = ColumnNameHelper.GetColumnNamesFrom<TOutput>();

        _mlContext = new();
        _pipeline = GetScoringEstimator(settings);
    }

    protected OnnxScoringEstimator GetScoringEstimator(Settings settings)
    {
        try
        {
            var estimator = settings.Hardware.Type switch
            {
                HardwareType.CUDA => GetCudaEstimator(settings.Hardware.GpuDeviceId!.Value),
                HardwareType.CPU => GetCpuEstimator(),

                _ => throw new NotImplementedException(),
            };

            return estimator;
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
            var options = _settings.Hardware.Type switch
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

        try
        {
            var options = new SessionOptions();
            options.AppendExecutionProvider_CUDA(gpuId);

            return options;
        }
        catch (InvalidOperationException)
        {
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

        return new();
    }

    [ExcludeFromCodeCoverage]
    private OnnxScoringEstimator GetCudaEstimator(int gpuId)
    {
        if (!_onnxProvider.IsGpuAvailable())
        {
            throw new GpuUnavailableException();
        }

        try
        {
            var estimator = _mlContext.Transforms.ApplyOnnxModel(
                modelFile: _modelFile,
                inputColumnNames: _inputColumnNames,
                outputColumnNames: _outputColumnNames,   
                gpuDeviceId: gpuId
            );

            return estimator;
        }
        catch (InvalidOperationException)
        {
            throw new GpuIdNotFoundException(gpuId);
        }
    }

    [ExcludeFromCodeCoverage]
    private OnnxScoringEstimator GetCpuEstimator()
    {
        if (!_onnxProvider.IsCpuAvailable())
        {
            throw new CpuUnavailableException();
        }

        var estimator = _mlContext.Transforms.ApplyOnnxModel(
            modelFile: _modelFile,
            inputColumnNames: _inputColumnNames,
            outputColumnNames: _outputColumnNames
        );

        return estimator;
    }
}
