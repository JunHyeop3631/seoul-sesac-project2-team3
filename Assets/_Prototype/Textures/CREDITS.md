# Texture credits

All sets below are **CC0 1.0 (public domain)**. No attribution is required; it is listed here for traceability.
Sources: ambientCG (https://ambientcg.com, CC0) and Poly Haven (https://polyhaven.com, CC0). All maps are 1024 x 1024.

Per set:
- `<Set>_Color.jpg` - albedo, copied unchanged from the source.
- `<Set>_Normal.png` - OpenGL / Y+ normal (ambientCG `NormalGL`, Poly Haven `nor_gl`), re-saved as PNG.
- `<Set>_MetalSmooth.png` - URP Lit metallic map: R = metalness (0 where the source has no metalness map), G = 0, B = 0, A = 1 - roughness.
- `<Set>_AO.jpg` - ambient occlusion, only where the source provides one.

Tile size = real-world width x height covered by one repeat of the texture. "stated" = given by the source; "estimate" = judged from the image.

| Folder | Asset | Source page | Download | License | Tile size |
|---|---|---|---|---|---|
| Carpet | Carpet012 | https://ambientcg.com/view?id=Carpet012 | https://ambientcg.com/get?file=Carpet012_1K-JPG.zip | CC0 | ~1.0 x 1.0 m (estimate) |
| WallPlaster | beige_wall_001 | https://polyhaven.com/a/beige_wall_001 | https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/beige_wall_001/ (`_diff_1k.jpg`, `_nor_gl_1k.jpg`, `_rough_1k.jpg`, `_ao_1k.jpg`) | CC0 | 3.0 x 3.0 m (stated) |
| CeilingTile | OfficeCeiling001 | https://ambientcg.com/view?id=OfficeCeiling001 | https://ambientcg.com/get?file=OfficeCeiling001_1K-JPG.zip | CC0 | 3.85 x 3.85 m (stated; 6 x 6 tiles, ~0.64 m per tile) |
| PartitionFabric | Fabric030 | https://ambientcg.com/view?id=Fabric030 | https://ambientcg.com/get?file=Fabric030_1K-JPG.zip | CC0 | ~0.5 x 0.5 m (estimate) |
| DeskLaminate | Wood090A | https://ambientcg.com/view?id=Wood090A | https://ambientcg.com/get?file=Wood090A_1K-JPG.zip | CC0 | 1.4 x 1.4 m (stated) |
| PlasticRough | Plastic013B | https://ambientcg.com/view?id=Plastic013B | https://ambientcg.com/get?file=Plastic013B_1K-JPG.zip | CC0 | ~1.0 x 1.0 m (estimate) |
| MetalPainted | Plastic001 | https://ambientcg.com/view?id=Plastic001 | https://ambientcg.com/get?file=Plastic001_1K-JPG.zip | CC0 | ~1.0 x 1.0 m (estimate) |
| Concrete | Concrete014 | https://ambientcg.com/view?id=Concrete014 | https://ambientcg.com/get?file=Concrete014_1K-JPG.zip | CC0 | ~2.0 x 2.0 m (estimate) |
| DoorMetal | green_metal_rust | https://polyhaven.com/a/green_metal_rust | https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/green_metal_rust/ (`_diff_1k.jpg`, `_nor_gl_1k.jpg`, `_rough_1k.jpg`, `_ao_1k.jpg`) | CC0 | 1.0 x 1.0 m (stated) |
| CorkBoard | Cork003 | https://ambientcg.com/view?id=Cork003 | https://ambientcg.com/get?file=Cork003_1K-JPG.zip | CC0 | ~0.5 x 0.5 m (estimate) |

Notes:
- MetalPainted uses ambientCG's Plastic001 (dark navy, scratched glossy surface). It reads as scratched enamel paint, and paint is non-metallic in PBR, so metalness 0 is physically right. The obvious "Metal027" black powder-coat set was rejected: it is unscratched and its metalness map is a flat 1.0.
- CeilingTile: the source also ships an Emission map (not copied); its metalness map is all 0, so R is 0.
- DoorMetal and WallPlaster (Poly Haven) have no metalness map; R = 0.
