2025.09.01~2025.09.07
📘 TIL: Photon Fusion vs PUN2 비교
🧩 공통점
- 둘 다 Exit Games에서 만든 Unity용 멀티플레이어 네트워크 솔루션
- Photon Cloud를 기반으로 작동하며, 룸 기반 매치메이킹 지원
- RPC, 네트워크 객체 동기화, 플레이어 관리 기능 제공

⚔️ 핵심 차이점 비교
|  |  |  | 
|  |  |  | 
|  |  |  | 
|  | Update()FixedUpdate() | FixedUpdateNetwork() | 
|  |  |  | 
|  |  |  | 
|  | PhotonView.RPC() | [Rpc] | 
|  |  |  | 
|  |  |  | 
|  |  |  | 



🧠 오늘 배운 핵심 포인트
- Fusion은 미래 지향적: 서버 권한 기반 구조 덕분에 치트 방지, 예측 보정, 고성능 처리가 가능해요.
- PUN2는 빠른 개발에 유리: 구조가 단순하고 Unity 개발자에게 익숙한 방식이라 빠르게 결과를 볼 수 있어요.
- Fusion은 Tick 기반으로 동작해 물리 처리나 시간 기반 로직에 더 정밀한 제어가 가능함.

🤔 느낀 점
처음엔 PUN2가 더 쉬워 보여서 많이 썼지만, Fusion을 접하고 나니 게임의 규모나 목적에 따라 선택이 달라져야 한다는 걸 실감했어요. 특히 PvP나 실시간 액션 게임을 만들 때는 Fusion이 훨씬 안정적이고 확장성이 좋습니다.


1. Fusion의 권한 구조 이해
- InputAuthority와 StateAuthority를 구분함으로써 클라이언트와 서버의 역할을 명확히 할 수 있었다.
- 클라이언트는 입력만 처리하고, 서버가 상태를 결정하는 구조 덕분에 치트 방지와 안정성이 강화됨.
2. RPC 구조의 직관성
- [Rpc] 어트리뷰트를 통해 클라이언트 → 서버 → 클라이언트 흐름을 명확하게 표현할 수 있었다.
- Rpc_CastSpell() → Rpc_ApplyDamage() → Rpc_EndGame()의 흐름이 깔끔하게 이어져서 디버깅도 쉬웠음.
3. Tick 기반 로직 처리
- FixedUpdateNetwork()에서 마나 회복을 처리하면서 시간 기반 동기화가 얼마나 중요한지 체감함.
- Runner.DeltaTime을 활용해 서버에서만 마나를 회복시키는 구조가 안정적이었다.
4. UI와 네트워크 변수의 연결
- UpdateAllUI()에서 Networked 변수들을 슬라이더에 반영하면서 로컬 UI와 네트워크 상태의 연결 방식을 익힘.
- Object.HasInputAuthority를 활용해 내 캐릭터의 UI만 업데이트하도록 분기 처리한 점이 핵심.
