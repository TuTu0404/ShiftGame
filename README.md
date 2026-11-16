# Sun Shift

Unity 2022.3.62f3c1 · URP · Cinemachine 3.1.7

打开 `Assets/SunShift/Scenes/SunShiftCityWhitebox 1.unity`，按 Play 试玩。

- WASD：移动；Q / E：旋转太阳。
- 滚轮：缩放；Tab：角色跟随 / 城市全览。
- 角色是老鼠外卖员，可自由走出阴影；亮处会被附近路人追击，回到阴影立即脱战，没有死亡机制。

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

## 路人测试与配置

当前测试场景为 `SunShiftCityWhitebox 1`。四个灰色胶囊体位于 `08_PEDESTRIANS`，在老鼠初始位置附近巡逻；共用 `Assets/SunShift/Prefabs/Pedestrian.prefab`，不同的速度、攻击参数、路径点和曲线控制柄以场景实例覆盖保存。修改某个路人的参数即可，不需要另建 Prefab；不要把个体参数 Apply 到共用 Prefab。

- 老鼠 `04_PLAYER/Player` 上的 `RatThreatTarget`：Detection Radius 为索敌半径（默认 12 米）；发现后持续追击，不因距离脱战；Scan Interval 为索敌检查间隔；Require Line Of Sight 开启时建筑会遮挡视线。完整脚底进入阴影或进入下水道都会隐藏。
- 路人 `PedestrianController`：Patrol Points 为相对出生位置的路径点（米），默认往返，Loop Route 可改循环；Walk Speed / Chase Speed 设置巡逻和追击速度，Waypoint Wait 设置到点等待时间。
- Attack Range / Attack Windup / Attack Cooldown 设置攻击距离、前摇和间隔。受击时老鼠短暂闪红，Hits Received 记录命中次数，On Attacked 事件可接外卖损坏等后续玩法；目前不扣血、不死亡、不传送。
- 选中对象可查看检测圈、攻击圈和巡逻路线。路人不会提供藏身阴影，避免追击者自身成为安全区。
- 修改建筑或可走地面后，运行 `Sun Shift > Pedestrians > Rebake Navigation`，再保存场景。寻路使用已注册的地面和实体建筑；动态车辆不参与烘焙。
- Play 中运行 `Sun Shift > Pedestrians > Verify Behaviour` 做回归验证，结果写入 `Artifacts/Pedestrian-verification.txt`。测试结束后退出 Play 再重新开始普通试玩。

### 贝塞尔巡逻

巡逻沿三次贝塞尔曲线按弧长匀速移动，追击和脱战返回仍使用 NavMesh。返回最近路径点后继续巡逻，往返模式反向走同一条曲线；Loop Route 连接首尾。Waypoint Wait 控制经过路径点时的停留（设为 0 可连续走），Patrol Turn Speed 控制转身速度。

Scene 开启 Gizmos 后显示真实曲线、编号与方向；选中路人可拖动路径点和青色方形控制柄。每个点两侧控制柄镜像联动，保持接点切线连续，支持 Undo 和 Prefab override。Curve Tangents 保存相对路径点的出切线，空数组使用自动切线。红色表示曲线与实体建筑或地面冲突；运行时遇到不可通行曲线会停止（Curve Blocked），调整控制柄后重新试玩。黄色虚线只显示追击/返回的实际寻路路径。

验证菜单：`Verify Bezier Geometry` 检查反向、接点和闭环；Play 中 `Verify Curved Movement` 检查场景曲线运动和匀速；`Verify Behaviour` 检查追击、攻击与返回。结果在 Artifacts 中。


### 地面和阴影 Layer

不再维护地面/遮光物引用列表。地面 Collider 所在物体设置为 `SunShiftGround`，建筑或其他遮光 Collider 所在物体设置为 `SunShiftShadow`，渲染器开启投射阴影；复制物体会继承 Layer 并自动参与检测。多层级模型应设置实际 Collider 所在子物体的 Layer。老鼠和路人不要设置成遮光层。

阴影、地面、建筑碰撞、路人视线及导航烘焙共用 LayerMask。遮光物的 Trigger Collider 可遮光但不阻挡移动。调整静态建筑后仍需重新烘焙导航，实时阴影判定无需登记或烘焙。调试菜单“验证 Layer 阴影检测”可验证新增、复制、分层过滤和 Trigger 行为。
