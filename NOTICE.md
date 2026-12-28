# Third-Party Notices for Deface.NET Unified Detector

This notice accompanies the bundled `deface.onnx` model weights shipped with [Deface.NET](https://github.com/michalgrzyska/Deface.NET) (MIT License), trained via `deface-new-models`.

## Model Architecture
- Clean YOLOX-style anchor-free detector (`CSPDarknetPAFPN` + decoupled detection head, `nano` variant) implemented from scratch in `src/deface_train/model.py`.
- No AGPL-3.0 / Ultralytics code or weights are used.

## Training Datasets & Attribution

### Faces — Open Images V7 (`Human face`, `/m/0dzct`)
- **Source:** https://storage.googleapis.com/openimages/web/index.html (images hosted via CVDF public S3 bucket `s3://open-images-dataset`)
- **License:** Annotations under **Apache-2.0**; Images under **CC BY 2.0** (attribution per Open Images metadata).
- **Changes made:** Filtered to class `Human face` (`/m/0dzct`), excluded `IsGroupOf=1` and `IsDepiction=1`, converted boxes to COCO format (`category_id=0`), deduplicated near-identical boxes (`IoU >= 0.85`), balanced and merged with license plate dataset.

### License Plates — Roboflow Universe (`license-plate-recognition-rxg4e`, v13)
- **Source:** https://universe.roboflow.com/roboflow-universe-projects/license-plate-recognition-rxg4e
- **Version:** v13 (COCO JSON export)
- **License:** [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- **Attribution:** Roboflow Universe Projects, *License Plate Recognition Dataset (v13)*. Licensed under CC BY 4.0. Changes made: class remapped to `license_plate` (`category_id=1`), subset balanced for joint training, letterboxed to `640×640`.

## Runtime Dependencies (C# / Deface.NET)
- `Microsoft.ML` (MIT License)
- `Microsoft.ML.ImageAnalytics` (MIT License)
- `Microsoft.ML.OnnxTransformer` (MIT License)
- `Microsoft.ML.OnnxRuntime` / `Microsoft.ML.OnnxRuntime.Gpu` (MIT License)
