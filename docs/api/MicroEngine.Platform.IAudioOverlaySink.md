# Interface IAudioOverlaySink

<div data-pagefind-weight="0.3">

Namespace: [MicroEngine.Platform](MicroEngine.Platform.md)  
Assembly: MicroEngine.Platform.dll  
Guide: [The platform host](../manual/backends.md#the-platform-host)  

A sink whose queue can still be added to: audio rendered earlier and not played yet accepts samples mixed into it.
A sink that queues far ahead of its device (browsers: the page renders once per frame, so its queue covers the
longest frame) implements it, and the engine's mixer starts a new sound in the queued audio, at the first frame it
still reaches, instead of after everything queued: the queue keeps playback safe from slow frames, and a sound waits
only for [OverlayFrom](MicroEngine.Platform.IAudioOverlaySink.md#MicroEngine_Platform_IAudioOverlaySink_OverlayFrom), not for the whole queue.

```csharp
public interface IAudioOverlaySink
```

## Remarks

Frames are counted as the sink's render function produced them: frame 0 is the first one it asked for after
[Start](MicroEngine.Platform.IAudioSink.md#MicroEngine_Platform_IAudioSink_Start_MicroEngine_Platform_AudioRender_). Both members are called by the render function, on the thread that renders (rule 1
of [IAudioSink](MicroEngine.Platform.IAudioSink.md)), and never block or allocate.

## Properties

### <a id="MicroEngine_Platform_IAudioOverlaySink_OverlayFrom"></a> OverlayFrom

The first rendered frame that samples added now still reach before the device plays it: the frames played so
far plus a margin for the time the addition takes to arrive. Never more than the frames rendered.

```csharp
long OverlayFrom { get; }
```

#### Property Value

 [long](https://learn.microsoft.com/dotnet/api/system.int64)

## Methods

### <a id="MicroEngine_Platform_IAudioOverlaySink_Overlay_System_Int64_System_ReadOnlySpan_System_Single__"></a> Overlay\(long, ReadOnlySpan<float\>\)

Adds interleaved <code class="paramref">samples</code> (the sink's format) to the queued audio from <code class="paramref">frame</code>
on, keeping each sum within -1..1. Frames the device has played by the time they arrive are dropped. The samples
are copied before it returns.

```csharp
void Overlay(long frame, ReadOnlySpan<float> samples)
```

#### Parameters

`frame` [long](https://learn.microsoft.com/dotnet/api/system.int64)

Rendered frame of the first sample frame; at least [OverlayFrom](MicroEngine.Platform.IAudioOverlaySink.md#MicroEngine_Platform_IAudioOverlaySink_OverlayFrom) when it was read.

`samples` [ReadOnlySpan](https://learn.microsoft.com/dotnet/api/system.readonlyspan\-1)<[float](https://learn.microsoft.com/dotnet/api/system.single)\>

Samples to add, all before the end of what was rendered.

</div>
