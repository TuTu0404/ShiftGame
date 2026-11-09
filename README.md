# Sun Shift

Unity 2022.3.62f3c1 · URP · Cinemachine 3.1.7

打开 `Assets/SunShift/Scenes/SunShiftCityWhitebox.unity`，按 Play 试玩。

- WASD：移动；Q / E：旋转太阳。
- 滚轮：缩放；Tab：角色跟随 / 城市全览。
- 角色只在阴影内移动，亮处阻挡通行，没有死亡机制。

## 文件结构

- `Assets/SunShift/Scenes`：当前城市白模场景。
- `Assets/SunShift/Scripts`：阴影通行、输入与相机控制。
- `Assets/SunShift/Editor`：白模编辑工具、Cinemachine 设置与验证。
- `Assets/SunShift/Meshes`：城市楼体与地面网格。
- `Assets/SunShift/Materials`、`Textures`：使用中的材质和棋盘格。
- `Assets/Settings`：项目渲染与质量配置。
- `Artifacts`：当前预览图和最近验证结果。
- `Backups`：文件清理前的可恢复备份，不参与 Unity 导入。

场景对象直接保存，可在编辑模式逐栋调整。城市目前是探索白模，尚未完成谜题流程。
详细说明见 `Assets/SunShift/README.md`。请勿随意运行重建菜单覆盖手动修改的布局。
