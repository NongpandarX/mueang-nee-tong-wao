# 🎮 Typhoon Whisper Isan ONNX Model Package

แพ็กเกจโมเดล Whisper ภาษาถิ่นอีสานที่ผ่านการเทรนด้วย LoRA จากโมเดล Typhoon Whisper
โครงงาน "แปลเด้อ! (Plae Der!)"

## โครงสร้างไฟล์ในโฟลเดอร์นี้:
- `onnx/encoder_model.onnx`: Acoustic Mel-Encoder (FP32)
- `onnx/encoder_model_int8.onnx`: Acoustic Mel-Encoder (INT8 สำหรับเกม/มือถือ)
- `onnx/decoder_model.onnx`: Autoregressive Text Decoder (FP32)
- `onnx/decoder_model_int8.onnx`: Autoregressive Text Decoder (INT8 สำหรับเกม/มือถือ)
- `unity_config.json`: การตั้งค่าและมิติของโมเดลสำหรับ Unity Sentis / ONNX Runtime C#
- `dialect_config.json`: รายการคำบ่งชี้สำเนียงอีสานและ Initial Prompt
- `tokenizer.json`, `vocab.json`: ข้อมูล Tokenizer สำหรับถอดรหัสข้อความภาษาอีสาน

## การนำไปทดสอบใน Unity:
1. คัดลอกโฟลเดอร์นี้ไปไว้ที่ `Assets/StreamingAssets/Models/whisper_typhoon_isan_v1/`
2. โหลด Encoder และ Decoder ผ่าน Unity Sentis หรือ ONNX Runtime C# API
3. ทดสอบเทียบผลลัพธ์กับโมเดลเดิมในโปรเจกต์ก่อนนำมาแทนที่
