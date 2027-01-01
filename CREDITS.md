# Credits

## Engine

- [Unity](https://unity.com) 6000.4 with the Universal Render Pipeline, for the 3D game in `Unity6/`. Unity's own terms apply; no engine files are included here.
- [Godot Engine](https://godotengine.org) 4.7, MIT license, for the earlier 2D version.

## Art

### The 3D game (`Unity6/`)

The rancher's body, face and clothes, and the recordings of real people he walks, jogs and runs with, come from the [Microsoft Rocketbox Avatar Library](https://github.com/microsoft/Microsoft-Rocketbox) (`Male_Adult_05` and its motions), © 2020 Microsoft, MIT license. The license is kept with the files in `Unity6/Assets/People/Rocketbox/LICENSE.txt`. His vest, shirt, trousers and shoes were recoloured for this project, and his hat, bandana, gun belt, holster and boot tops were made for it.

The 32 townsfolk are from the same library and license: 32 more of its adults and children, and 29 of its recordings (talking, listening, sitting, working, reading, drinking, waving and walking). Their modern clothes were repainted for the 1880s with `Unity6/Tools/paint_folk.py`, some modern hats and badges were taken off, and their skirts, aprons, coat tails, bandanas, ties, spectacles and hats were made for this project. The recordings were shortened and compressed.

The revolver is [Colt Single Action Army](https://sketchfab.com/3d-models/colt-single-action-army-6ccdd2a5b4164e57acbaf770cc15615e) by Foxx Assets, licensed under [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/), obtained through the [Objaverse](https://objaverse.allenai.org/) collection. Changes: the barrel was shortened, the cylinder and hammer were separated so they move, and the steel and walnut were recoloured.

The scanned ground, rock and timber in `Unity6/Assets/Resources/Surfaces/` are from [Poly Haven](https://polyhaven.com), CC0: `dirt_floor`, `gravelly_sand`, `forrest_ground_01`, `cliff_side`, `rock_face_03`, `rough_wood` and, on the beds of the creek, pond and hot pools, `ganges_river_pebbles`. The world shader lays them over the project's own shapes and colours. The buildings wear `weathered_brown_planks`, `brown_planks_09`, `green_rough_planks`, `blue_painted_planks`, `brick_wall_006`, `rustic_stone_wall`, `clay_plaster`, `corrugated_iron_02` and `rusty_corrugated_iron`, by Rob Tuytel, Dimitrios Savva, Rico Cilliers, Jan Burghardt, Amal Kumar, Jenelle van Heerden, Sergej Majboroda and Charlotte Baglioni, also Poly Haven, CC0; `Unity6/Tools/buildings/bake.py` cuts single boards out of the first four. The buttes wear `marble_cliff_04` and `marble_cliff_06` by Amal Kumar, with `gray_rocks` by Dimitrios Savva on the slopes below them, also Poly Haven, CC0; `Unity6/Tools/cliffs/bake.py` prepares them and measures the relief the cliffs are cut with. The ripples, froth and bed light on the water were made for this project by `Unity6/Tools/water/bake.py`.

The trees, bushes, rocks, logs, stumps, grass, flowers, crops and tools in `Unity6/Assets/Resources/Wild/` were prepared in Blender with the scripts in `Unity6/Tools/wild/`, which simplify them, photograph their leaves and make lighter versions for a distance. They come from:

- [Poly Haven](https://polyhaven.com), CC0: `island_tree_01`, `island_tree_02`, `tree_small_02`, `jacaranda_tree`, `fir_sapling_medium`, `pine_sapling_medium`, `searsia_lucida`, `boulder_01`, `namaqualand_boulder_02` to `_06`, `rock_07`, `rock_09`, `dead_tree_trunk`, `dead_tree_trunk_02`, `wooden_axe_02`, `picke_dirty_01`, `handsaw_wood`, `watering_can_metal_01`, `wooden_hammer_01`, `grass_medium_01`, `grass_medium_02`, `flower_gazania`, `flower_ursinia`, `periwinkle_plant` and `weed_plant_02`. The stumps are the two island trees sawn off. The scythe was modelled for this project and wears the textures `rough_wood` and `rusty_metal_02`. The bean plants wear periwinkle leaves and the yuccas wear blades of `grass_medium_02`; both were modelled for this project.
- [Saguaro](https://sketchfab.com/3d-models/saguaro-cd04754f15b7469a89fdcfb701a2522c) by Phil.Devine, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: the ground around it was cut away, it was simplified, and it is tinted green.
- [Opuntia (Prickly Pear) Cactus](https://sketchfab.com/3d-models/opuntia-prickly-pear-cactus-bbc37de8363e45b5a33175942ffe7368) by cook4986, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: its surroundings were cut away, it was simplified, and it is tinted green.
- [Tool Practice- Hoe](https://sketchfab.com/3d-models/tool-practice-hoe-fd508dade2bb4f7c9b56f01b29435b58) by Mateus Schwaab, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and turned to fit the hand.

- [Corn! Corn! Corn!](https://sketchfab.com/3d-models/corn-corn-corn-10187bc37c9e42ef8770b28452ee7cd3) by Tiia Tuulia, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: taken apart into stalk, leaves and cobs, rebuilt at four ages, recoloured and simplified.
- [Wheat - FREE](https://sketchfab.com/3d-models/wheat-free-ddff74ac0661414a9478bd4d7581c854) by Yaroslav Karas, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: only the heads are used, on new stalks, as the ripe hay.
- [Cattail Plant](https://sketchfab.com/3d-models/cattail-plant-c50630051edd4a7daa9708f6b31c021f) by SXuno, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized, regrouped and simplified.
- [Lily pads](https://sketchfab.com/3d-models/lily-pads-695d23db452744e2bc0bc90f6c95b5cb) by kkay1456, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: separated, resized, simplified, and the flowers made paler.

The last seven were obtained through the [Objaverse](https://objaverse.allenai.org/) collection.

The horses and cattle in `Unity6/Assets/Resources/Herd/` were given skeletons, hair, coats and lighter versions for a distance with the scripts in `Unity6/Tools/herd/`. They come from:

- [HORSE [DRAFT HORSE]](https://sketchfab.com/3d-models/725065392aad4b04b7a172f8cd965497) by BlueMesh, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized, given a skeleton, new mane and tail, four new coats, a blanket, bridle and straps, and simplified.
- [Cow Skin](https://sketchfab.com/3d-models/f79f2bc987f94c9ead02a36844e7c48b) by GSCreations, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized, given a skeleton, recoloured in three coats, and simplified.
- [Western Horse Saddle](https://sketchfab.com/3d-models/8bde6991ce9a4be5994499df9aa0dc89) by Nicole Gueli, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: fitted to the horse and simplified.
- Their walk, trot and gallop were measured from Eadweard Muybridge, *Animal Locomotion* (1887), plates 576, 596 and 626, which are in the public domain. Scans: Boston Public Library, on Wikimedia Commons.

The other animals were prepared with the scripts in `Unity6/Tools/fauna/`. They are in `Unity6/Assets/Resources/Herd/`, except the cats, which are in `Unity6/Assets/Resources/Props/`. All were resized and simplified.

- [Chicken](https://sketchfab.com/3d-models/98830a78e8c54354a7fbe5ca8346fbf9) by pooiloui2, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the hens. Given a skeleton and new movement, recoloured in three breeds.
- [Animated Chick](https://sketchfab.com/3d-models/8fffaef7902c4823834dd783a99c4316) by FourthGreen, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the chicks. Recoloured.
- [Dingo Walk Final](https://sketchfab.com/3d-models/c84f409d36be4523a1fbf06a2f35c960) by BeThere (betherevt), [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the coyotes and Biscuit the dog. Reshaped, repainted and given new movement.
- [Gazelle](https://sketchfab.com/3d-models/4afbf4bd95764e32b8a29168cb2549da) by hendrikReyneke, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the pronghorn. Reshaped, new horns and coat, given a skeleton.
- [Rabbit Rigged](https://sketchfab.com/3d-models/e7213589744d436b9d96e2dbb31198a5) by FourthGreen, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the cottontails. Resized and repainted.
- [Marmot rig](https://sketchfab.com/3d-models/bf70e9fdea114943b0dc5cff336bf3e0) by quentin.cdt, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the prairie dogs. Reshaped and repainted, given new movement.
- [Gambel's Quail - Callipepla gambelii](https://sketchfab.com/3d-models/5916c6d5095945e5a8033d88ba1e5a22) by MooreLab, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the quail. Given legs, a skeleton and movement.
- [Crow](https://sketchfab.com/3d-models/45a169ef98804f06a9b7a4af1a04d6f9) by zixisun02, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the ravens, magpies and roadrunners. Reshaped and repainted, given a skeleton.
- [Scarlet Tanager](https://sketchfab.com/3d-models/1b850768909c4d5487f2a0c6eec1a49b) by RISD Nature Lab, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the perched songbirds. Repainted as four kinds, given a skeleton.
- [Dove Bird Rigged](https://sketchfab.com/3d-models/6b91be2a28fb4404a2d57d5ca98bd4dc) by FourthGreen, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for songbirds in flight. Repainted.
- [Pigeon](https://sketchfab.com/3d-models/5884a0f5200c44ceaa7d0399bea577f9) by FourthGreen, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for ravens, magpies, ducks and quail in flight. Repainted.
- [Seagull](https://sketchfab.com/3d-models/dc42ffc81c86480e9e7f7752fa134174) by Dayvable, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the vultures, hawk and geese. Reshaped and repainted.
- [Duck_Walk (Free)](https://sketchfab.com/3d-models/415584bc3224484fba20a482592e2157) by Nyilonelycompany, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the ducks. Repainted.
- [Japanese Pit Viper](https://sketchfab.com/3d-models/6c0a89fdbce44ebc933a04f27326bf98) by ffish.asia and floraZia.com, [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Used for the rattlesnakes. Recoloured, given a rattle, a skeleton and movement.
- [Japanese Grass Lizard](https://sketchfab.com/3d-models/8ec4811184f34fc5b6699eca34008f68) by ffish.asia and floraZia.com, [CC0](https://creativecommons.org/publicdomain/zero/1.0/). Used for the lizards. Recoloured, given a skeleton and movement.
- [Animated Flying Fluttering Butterfly Loop](https://sketchfab.com/3d-models/80f8d9a6dadc411e89ca366cb0cfb0d9) by LasquetiSpice, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the butterflies and moths. Recoloured.
- [Dragonfly](https://sketchfab.com/3d-models/3cbbe9177ae24f1a8ca953ca7eb8bb86) by 7SkyArtist, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the dragonflies. Body only, recoloured.
- [Bat](https://sketchfab.com/3d-models/28af38de4d2c401d809148c7f63a73f9) by matisosanimation, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the bats. Resized.
- [Sleeping Cat On The Bed 1 - 3D scan](https://sketchfab.com/3d-models/ae07a741be6944e8ba5e2657069d3aaf) by Alben Tan (albentan2012), [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the tabby cat. Cut out with its blanket.
- [My other cat](https://sketchfab.com/3d-models/188c5a603ca64993b89bdc57ae0e047d) by Abby Crawford, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Used for the ginger cat. Cut out with its blanket.
- The coyotes, the pronghorn and Biscuit at a trot move by the same Muybridge plates as the horses.

The three models were obtained through the [Objaverse](https://objaverse.allenai.org/) collection.

The barrels, chairs, wagons, tents and other things in `Unity6/Assets/Resources/Props/` were resized, simplified and given lighter versions for a distance with the scripts in `Unity6/Tools/props/`. They come from:

- [Poly Haven](https://polyhaven.com), CC0: `wine_barrel_01`, `wooden_barrels_01`, `wooden_crate_02`, `wooden_crate_01`, `wooden_bucket_01`, `painted_wooden_chair_01`, `wooden_table_02`, `round_wooden_table_01`, `wooden_stool_01`, `Rockingchair_01`, `wooden_lantern_01`, `treasure_chest`, `wicker_basket_01`, `wooden_ladder`, `painted_wooden_bench`, `brass_pot_01`.
- [Coach Draft](https://sketchfab.com/3d-models/3f7be769c796490ea28fc72c29cdb76a) by artimiz, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized, simplified, and its wheels separated so they turn.
- [Wild West - Carriage](https://sketchfab.com/3d-models/fa88f19121de41c0aa2a74c6d20ef95b) by ta.holovan, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: taken apart into a covered wagon, a handcart, a tray, crates and a sack, the canvas bleached, and simplified.
- [Old wooden Wagon](https://sketchfab.com/3d-models/8e92e18ae53d484ab334eede6421f0d5) by Peter Nox, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized, simplified, and its wheels separated so they turn.
- [Mine Cart](https://sketchfab.com/3d-models/2beeab5f44704421bc10cd310db96860) by Xillute \| Dev, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized.
- [Mine Cart Emty](https://sketchfab.com/3d-models/8aab44c7af2b49e9880708862e7f4026) by Xillute \| Dev, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized.
- [Campfire](https://sketchfab.com/3d-models/1f6834effb514d4c8a0fd34accb88251) by Mandrake, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Worn Black Trunk](https://sketchfab.com/3d-models/cd4f656a7736481993234dbdfba48fd9) by tommccall41, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Old water pump](https://sketchfab.com/3d-models/a4d4dc74c3d04053a4578f3b734aabaa) by Z0DI4C, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized, simplified and its colours dulled.
- [Old West Fort Asset Pack](https://sketchfab.com/3d-models/d2bc9b03116a42a3871d84bf6abf97f9) by Jen S Abbott, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: only the tent is used, resized.
- [Rainbow Trout](https://sketchfab.com/3d-models/a3c84afcb0324e9c9cac63697e066229) by GentryHS EAST, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Old wooden fishing rod](https://sketchfab.com/3d-models/22122a47684e461099495bcc1de6d9d3) by 20001341, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Bedroll](https://sketchfab.com/3d-models/95739ba3544f419e8f191ab4606dbadb) by Lockstar64, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Fruit Crate](https://sketchfab.com/3d-models/c26b14724fa7479f9e2dfb7a59ae9163) by dgeraci, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Medieval Food Stall](https://sketchfab.com/3d-models/7d9b2922dd0941dab820c4763078c789) by SpatialNeglect, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: its ground and herbs removed, resized and simplified.
- [Cow Cranium](https://sketchfab.com/3d-models/f2ba012bddca43e1aff1717890be0623) by Benjamin, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Anvil, Water Bucket And Water Trough](https://sketchfab.com/3d-models/fddb4946ae574427a2d4ccc1fb17e33a) by RBG_illustrations, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: only the anvil is used, resized.
- [Medieval Grindstone](https://sketchfab.com/3d-models/eb2ae5a1c1014ee989339ef8325ed804) by Thangzy, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized.
- [Old-fashioned butter churn](https://sketchfab.com/3d-models/fea0a35127c64d8e925a4cbc2aeb8c3c) by denijulie, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Wooden Support Beam](https://sketchfab.com/3d-models/93e44ade0d8548d3afcd5c2ce01203c8) by Cianon, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized.
- [Haybale](https://sketchfab.com/3d-models/5b1520c74eac4d6c9a0687552f5e578c) by wardcas, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: cut free of its ground, resized and simplified.
- [Old Fashioned Outhouse](https://sketchfab.com/3d-models/adf13b3e678042c28a3f60483a0b827a) by max_imum, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Winchester 1873 Free Model](https://sketchfab.com/3d-models/c781f7f4ad8042f789b979ebbbe75944) by Danya, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Iron Ore (FREE)](https://sketchfab.com/3d-models/93118b922cbb48caa4f45b16592fa519) by VX-Designs, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized.

The furniture, prepared the same way:

- [Poly Haven](https://polyhaven.com), CC0: `ArmChair_01`, `GreenChair_01`, `bar_chair_round_01`, `BarberShopChair_01`, `book_encyclopedia_set_01`, `wooden_candlestick`, `vintage_oil_lamp`, `GothicCabinet_01`, `wooden_bowl_01`, `painted_wooden_cabinet`, `painted_wooden_cabinet_02`, `painted_wooden_nightstand`, `painted_wooden_sofa`, `potted_plant_01`, `potted_plant_02`, `ornate_mirror_01`, `brass_vase_01`, `side_table_tall_01`, `Sofa_01`, `spinning_wheel_01`, `tea_set_01`, `vintage_cabinet_01`, `vintage_grandfather_clock_01`, `old_bed_frame`, `vintage_wooden_drawer_01`, `wooden_bookshelf_worn`, `WoodenTable_01`, `WoodenTable_03`, `mantel_clock_01`, `jug_01`.
- ["Star 6" Cast Iron Stove from Sukeek's Cabin](https://sketchfab.com/3d-models/da4bd868e0c04fc59678391b0128ede8) by Jefferson Patterson Park and Museum, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Potbelly Stove (Free)](https://sketchfab.com/3d-models/960fb2a40da5473e8ac0721a3eb4c4e5) by wolfgar74, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: its pipe shortened, resized and simplified.
- [Old Piano](https://sketchfab.com/3d-models/8b6b1487054a4a1b9a640387f5b819c2) by paraverun, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Pool Table (Animation)](https://sketchfab.com/3d-models/0f2ae181a2dd4b00a6ec25073692037f) by Anthony Yanez, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: its cues removed, resized and simplified.
- [Willoughsby Sewing Machine](https://sketchfab.com/3d-models/0d0e00e5735440efa86b5da2ea8498b1) by Kuba Wójcik, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Antique Iron Safe](https://sketchfab.com/3d-models/196cf0d3d5094b50874dbf51064a7d3e) by pixelgrapher, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Church bench 2](https://sketchfab.com/3d-models/5ff95fc42d3643dc870f8958fd3fed2d) by Elisey, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Printing Press](https://sketchfab.com/3d-models/2f80891c2e494134822db52136f5450c) by Amethyst Costello, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Antique wooden desk](https://sketchfab.com/3d-models/67cc4558a0e74bb6be61a1af1eb13b66) by Lorenzo Drago, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Antique Desk](https://sketchfab.com/3d-models/c491f647da5947978ba8113951ee2efc) by mtcollings, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Old western bar](https://sketchfab.com/3d-models/92bbdbca832a49d793df3d0448938091) by gallacs, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: cut into a length of counter and a back shelf, resized.
- [Wooden Coffins](https://sketchfab.com/3d-models/23f49c5ab417455a9d8fca828919354e) by Shaddy, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Glass Bottles](https://sketchfab.com/3d-models/334377879cb4475d9a4720a2f7c4cf55) by FrodoUndead, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: three of the bottles are used, resized.
- [Deerhead](https://sketchfab.com/3d-models/d28946e401a5474a8d63f2184704b5db) by ncassab, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [1900 dress form](https://sketchfab.com/3d-models/6353b94707ae4e799509364efb4480c1) by Aleksei Moskvin, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Medieval Bellow](https://sketchfab.com/3d-models/cd10ba96feed402baa7ab96eda3b2fa6) by Thangzy, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized and simplified.
- [Old Stove](https://sketchfab.com/3d-models/af6ed173a96445088a6c5a6f0fd7220b) by Arkikon, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: its chimney shortened, used as a forge, resized.
- [Rustic Fireplace](https://sketchfab.com/3d-models/555ad0c9171e4e4191ad7aea96ab44dd) by Loïc Norgeot, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: its flames and sparks removed, resized and simplified.
- [Old Bed](https://sketchfab.com/3d-models/210be84bcb5449f5a9f66a923c8ae307) by donnichols, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized.
- [Prison cell door](https://sketchfab.com/3d-models/f8148fab4dc44903b9644170edf0e58c) by Rivaldragon, [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Changes: resized.

All but the Poly Haven pieces were obtained through the [Objaverse](https://objaverse.allenai.org/) collection.

All other models, item pictures and shaders are generated by the project's own C# and shader code. The hoofbeat, whistle, train, anvil, saloon piano, footsteps, birdsong and other animal and insect sounds are synthesized the same way. The piano plays "Oh! Susanna" by Stephen Foster (1848), which is in the public domain. `Unity6/Assets/Resources/` also holds copies of Ninja Adventure icons, sounds and music and of this project's own placeholder and field icons, credited below.

### Asset packs

Add one row per pack as it goes into `assets/`. Keep the pack's own license file next to its art.

| Pack | Author | License | Source URL | Used for | Folder |
|---|---|---|---|---|---|
| Ninja Adventure Asset Pack | [Pixel-boy](https://pixel-boy.itch.io/) and [AAA](https://www.instagram.com/challenger.aaa/) | CC0 1.0 (public domain). Attribution not required but appreciated. | https://pixel-boy.itch.io/ninja-adventure-asset-pack | Ground, river, trees, rocks, plants, yard furniture (woodpile, hay, barrel, lantern, hitching rail, clothesline, scarecrow), the bed, barrel, pail and candle in the cabin, crate, the bases of the player character, the townsfolk, the rattlesnake and the coyote, the town's wagons, the barrels, sacks and crates in the store, the woodpile and barrel in the carpenter's shop, tool and resource icons, UI panels, sound effects, music | `assets/ninja_adventure/` (only the files the game uses; license in `LICENSE.txt`) |

### Font (`assets/fonts/`)

- `dry_creek.fnt`, `dry_creek.png`: the game's pixel font. Original to this project: drawn by hand in `tools/dry_creek_font.txt` and built by `tools/build_font.gd`.

### Derived art and sound (`assets/derived/`)

Made from Ninja Adventure files by `tools/build_derived_art.gd` and `tools/build_derived_audio.gd`, so still CC0:

- `water_on_dirt.png`: the pack's water-on-dirt tiles recoloured from purple to blue.
- `soil_dry.png`, `soil_wet.png`: the pack's soil tiles with the soil colours deepened.
- `cowboy_walk.png`: the pack's "Inspector" character with his trench coat recoloured into a blue work shirt, and his white fedora replaced by a brown cowboy hat drawn for this project.
- `road.png`: the pack's darker-dirt patch tiles recoloured to the paler colour of a packed road.
- `cowboy_aim.png`: the same recolour of the Inspector's "attack" pose (arm thrust out), used as the stance for aiming a gun.
- `rattlesnake.png`: the pack's green snake (`Snake3`) recoloured in sandy browns with a pale tail tip.
- `coyote.png`: the pack's white dog (`Animal/DogBlack`, sitting and running) recoloured in a coyote's grey-buff, its collar turned into a pale throat.
- `log_cabin.png`: not from a pack image. Drawn by `tools/cabin_painter.gd` for this project in the pack's colours, because the pack's buildings are Japanese houses. Original to this project.
- `cabin_room.png`: the inside of the cabin (log walls, board floor, stone fireplace, rug), drawn the same way by `tools/cabin_room_painter.gd`. Original to this project.
- `cabin_furniture.png`: the pack's table, chair, stool, trunk, shelf and dresser with their bright orange paint swapped for plain wood colours.
- `town/`: the town's false-front buildings, their porches and boardwalks, the water tower, the well (whole, and caved in) and the trough. Not from pack images: drawn by `tools/town_painter.gd` for this project in the pack's colours. Original to this project, except `town/wagon.png`, which is the pack's two carts in plain wood colours.
- `store_room.png`, `store_counter.png`: the inside of the general store, drawn the same way by `tools/store_room_painter.gd`. Original to this project.
- `workshop_room.png`, `workshop_bench.png`, `lumber.png`: the inside of the carpenter's shop, by `tools/workshop_painter.gd`. Original to this project.
- `townsfolk/`: `storekeeper.png`, `smith.png`, `carpenter.png`, `gentleman.png` and `settler.png` are the pack's "Master", "Monk", "OldMan", "Noble" and "Woman" characters, the first three with clothes (and the carpenter's hair) recoloured. `ranch_hand.png` is made from the "Inspector" like the player character, with a straw-coloured hat and a red shirt.
- `river_loop.wav`: ten seconds of the pack's `River.wav`, mixed to mono and blended end to start so it loops.
- `field/` contains the original corn and bean growth strips, seed packets, produce, tile cursor, HUD frames and icons drawn by `tools/field_art.gd`. These replace the earlier placeholder crops and cursor in play.

### Placeholder art (`assets/placeholder/`)

Simple shapes generated by `tools/gen_placeholder_art.gd` for things the pack has no match for: the fence and gate, the saw, the coyote pelt, the corn and bean crops, their harvested items, the tile cursor, and the revolver and its rounds (drawn in the pack's colours). Original to this project, no third-party license. Meant to be replaced.

## Audio

All from the Ninja Adventure Asset Pack (CC0, see above), in `assets/ninja_adventure/audio/`.

- **Sound effects** (`sfx/`): 27 of the pack's sounds, under their pack file names. `resources/sounds/` says which game sound uses which file.
- **Music** (`music/`): three of the pack's tracks, renamed: `calm_village.ogg` (33 - Calm Village), `chill.ogg` (27 - Chill), `clearing.ogg` (11 - Clearing).
- **River** (`assets/derived/river_loop.wav`): cut from the pack's `Sounds/Ambient/River.wav`.
