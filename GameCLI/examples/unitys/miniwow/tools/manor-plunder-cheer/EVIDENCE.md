# 本机证据复核

目录相对于 client/Library/GameCLI/Continuous。每行从 protection.json 核 archive、typed、completeNamespace 和各自镜像的 SHA256。restoration.json 核两种精确恢复、活动备份、编辑器及录制进程。Console 取 final-console.json 中 error 查询。完整状态和父链仅保留在本机。

各次命令、点击、时钟、检查点分别见运行目录下实际存在的 unity.jsonl、actions.jsonl、waits.jsonl、transactions.jsonl。封片见 recordings-000001/video-index.json 和 clip-*/window-video。逐片重新核对 MP4 及 PTS 文件摘要。下列哈希为文件 SHA256 前十二位。

|运行|秒|双镜像|恢复与停用|Console 错误|MP4 / PTS|
|---|---:|---|---|---:|---|
|Plunder-Dev01/20261217-055828-c0bb1e37|71.3|True|True|0|19fddb37dc82 / 8a4e81f8286b|
|Plunder-Dev02/20261217-055944-ce4aadd6|66.22|True|True|0|119004b6b8d9 / c81084613d7a|
|Plunder-DevCheer/20261217-060533-92954584|114.3|True|True|0|92a5e4231a41 / 4b75ead99c96|
|Plunder-GatherCheckColdMain/20261217-084043-2c385b37|22.46|True|True|0|15d49f6b9ef3 / 64a0de2759d7|
|Plunder-GatherCheckFixedMain/20261217-084542-1134c785|25.66|True|True|0|a4293bc18bc2 / 4fe0ddca7280|
|Plunder-GatherCheckOwnedMain/20261217-084907-7d6603b6|22.2|True|True|0|42e6d80f04ed / 29be33f54a63|
|Plunder-MainCheck/20261217-060310-11a47e92|138.37|True|True|0|06602f715034 / 4b1daf4a454b|
|Plunder-R1Layouts/20261217-060746-d597ad1d|59.82|True|True|0|0000d2439348 / 57491f727c83、6e82c5c62749 / 6fc2877b8a37、4708ab20c56a / 0851be571b31|
|Plunder-R1Main/20261217-061136-054e26c4|122.71|True|True|0|144e64c8a975 / 50afb3763113|
|Plunder-R1Raid/20261217-060846-408735f4|168.78|True|True|0|d628b05f2353 / ff61ded012ea|
|Plunder-R2Cards/20261217-063051-1de7ae49|142.97|True|True|0|a26655e9996a / cafeb370f6a3|
|Plunder-R2Cheer/20261217-063518-f7dac83d|154.69|True|True|0|6648937b08af / b87f116f4d86|
|Plunder-R2Defense/20261217-063314-805c8a60|122.48|True|True|0|b395df5af104 / 1f003c984a2c|
|Plunder-R2Layouts/20261217-062938-db45eead|72.26|True|True|0|d649c0d2cc70 / bb5810fed49e、9ed76bad2375 / c265e0bdfc6c、ab4b447f7d26 / cadd85a21eee|
|Plunder-R2Main/20261217-063753-d2e4f935|195.44|True|True|0|2e205df45e29 / f4889c6bd423|
|Plunder-R3Defense/20261217-070320-8824bd03|145.14|True|True|0|fb21cc4b9744 / b0c826c4e48d|
|Plunder-R3Layouts/20261217-065941-21be20ee|64.65|True|True|0|19f82cb6400a / 3bc3a5ab15be、1d0bad7157b4 / 29f3156fb410、38d1633125a1 / 735f973c878f|
|Plunder-R3Main/20261217-070546-b7651ef5|1817.63|True|True|0|7353e9c7f4f1 / 4306e8c7fc3c、907dc86aa794 / 02cdd2e3c197、eb6a8057c36a / 1de4aaead81a、989c38a1bf82 / 12dc449f9491、810f1816e6b4 / 441c5a26ccea、b21b743b492a / 8ddbfab45a3d、1b547e841f93 / aeabcd2485f1、f8de2504e954 / d04d2e2b2df7、cff9e90a1fc9 / 50fb62053d71、7e7825d3cad1 / bd7536c3d0c7|
|Plunder-R3Queue/20261217-070046-7a8d8271|45.2|True|True|0|59c60b9da7a6 / f2d76282deda|
|Plunder-R3Support/20261217-070132-70ea99ba|107.67|True|True|0|57dda642c81b / 6bb14a673aa1|
|Plunder-R4Defense/20261217-082302-fb547dca|93.79|True|True|0|a2c30446ca3b / bb3360732195|
|Plunder-R4Main/20261217-082439-53f3972f|211.94|True|True|0|b600fd53a4b4 / 1b46d1a2d3e7、fc6fc9ed82be / 80602a3d04da|
|Plunder-R4Queue/20261217-082039-6e95f7a7|57.32|True|True|0|ed66b9fc1e12 / 4c9ed371f80f|
|Plunder-R4Support/20261217-082140-3b94338e|81.48|True|True|0|8578db46a3dc / d99ddb6f691b|
|Plunder-R5AidMain/20261217-085458-f8917ab2|129.65|True|True|0|5348e6f05e64 / e53a41aee99f|
|Plunder-R5Main/20261217-085710-a7bf465a|3495.77|True|True|0|05390d236493 / 3bafe86e7449、7c924d2bc497 / 8746c8bf6f7f、3ea152d4ca9a / c4eb7d8e4814、b5c9f2d9b3d6 / 8335a16a0376、5c4fcd1fba55 / f21e214734fd、2defb6438f77 / 8379cd2b23a7、761a6087a3ce / 53eaf56a011a、72d0dc70e365 / 78365557460b、5b68058cfa38 / 2991d31d54ee、1e4178b94af1 / 0f0be60d7bc6、72b0d96b0914 / f49e1b2f7b30、d171c97edc77 / 1a3043e8b30f、eb8e46ae8a90 / 98541f566328、e65313c940d4 / 24eff820a5a0、5be45a5b0897 / 4bd1b4ef3cbb、e64bcd63f6a6 / d4ef1ffbc798、ea49bb82233f / 7825218049d6、dbb915ae82b0 / 53782b2b6304、31fc36752714 / 35de6e153614、8d618456fae6 / 47cbaeec6edb、cd40f0483e6f / eca45633987e、30002a62745b / b20ed38bf0ab|
|Plunder-R5Queue/20261217-085417-6151acaa|39.5|True|True|0|4d27025fd69e / 25a3d2955450|
|Plunder-R6ForgeMain/20261217-100759-0a36095d|197.47|True|True|0|6d5c187bb36a / 42e4d602bcfd、e6355ea7e6ac / 1ae75fc223cb|
|Plunder-R6LossMain/20261217-100719-5385659f|37.24|True|True|0|44ffa0a188e6 / 73dd699bc85f|
|Plunder-R6Queue/20261217-100636-6ffd10d8|41.6|True|True|0|14c41793ac66 / da666470cd65|
