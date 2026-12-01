using UnityEngine;

namespace GameBootstrapUtils
{
    public partial class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            // 初始化游戏系统
            InitializeCardService();
        }
    }
}