# Model inference inside a Unity Player

Check the package ID, resolved version, namespace and imported model metadata first. For Unity 6000.3 consult the package listing for `com.unity.ai.inference`. Different generations of the API use different worker, tensor and readback calls. Start from the examples for the installed package. [Unity 6.3 package entry](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.ai.inference.html) · [Sentis 2.4 manual](https://docs.unity3d.com/Packages/com.unity.ai.inference@2.4/manual/index.html)

## Correct classes, wrong positions

Use a fixed input with distinguishable corners, a known aspect ratio and a reference output from the exporter. Capture the input tensor and raw outputs at the same preprocessing stage in both environments. Compare shape, element type, axis order, RGB order, orientation, range, color transfer, normalization and padding. Shape alone is inconclusive. An image can have valid dimensions while the content is mirrored or the wrong channel is normalized.

For a 1,280 × 720 image letterboxed to 640 × 640, the scale is 0.5. The scaled height is 360, leaving 140 pixels of padding at each vertical edge. A prediction at pixel (320, 230) in the model input maps back to (640, 180) in the original image with matching top-left origins. Subtract the padding before dividing by scale. If the detector returns normalized coordinates, convert them to the model's pixel space first. Handle differing origins once at the presentation boundary. Test a point in the padding and a second non-square input.

If raw scores agree but the displayed label differs, check index-to-label ordering, logits versus probabilities, confidence threshold, suppression order and multiple-output selection. Compare known references within a tolerance chosen from expected numeric behavior. A small score perturbation near a decision boundary can change the winning label. Record the margin to the runner-up.

## Correct output, irregular frames

Separate model import, worker creation, first inference, repeated scheduling, input conversion, backend work, CPU readback and UI synchronization. Capture memory and latency with a bounded number of outstanding requests. A very short scheduling call can precede a long readback. Where the next consumer is a shader, consider keeping the result on the GPU. For CPU decisions, measure the age of the result when applied to gameplay. Tag requests with frame ID and actor generation. Discard stale callbacks and release owned data.

For example, the 2.2 documentation describes an output view with potentially pending work and a separate asynchronous operation that creates a CPU copy. Determine ownership of the view and copy before replacing the worker or rescheduling it. Test disabling the component during a readback and recreating the scene. Retained memory should settle after requests finish. Validate the build on a target device with its supported backend, including the fallback path when an operation is unavailable. [Asynchronous readback in 2.2](https://docs.unity3d.com/Packages/com.unity.ai.inference@2.2/manual/read-output-async.html)
