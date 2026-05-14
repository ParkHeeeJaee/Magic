import Image from "next/image"

export default function WutheringWavesLanding() {
  return (
    <div className="min-h-screen bg-background">
      {/* 반응형 네비게이션 */}
        <nav className="fixed top-0 left-0 right-0 z-50">
          <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="flex justify-end items-center h-14 sm:h-16">
              {/* 다운로드 버튼 */}
              <div className="flex items-center">
              <a 
                href="https://www.ssafy.com/ksp/jsp/swp/swpMain.jsp" 
                target="_blank" 
                rel="noopener noreferrer"
                className="hover:scale-105 transition-transform duration-200 cursor-pointer"
              >
                <Image 
                  src="/images/topbarbutton.png" 
                  alt="다운로드" 
                  width={180}
                  height={60}
                  className="w-32 h-10 sm:w-40 sm:h-12 lg:w-44 lg:h-14 object-contain"
                />
              </a>
            </div>
          </div>
        </div>
      </nav>

      {/* 반응형 히어로 섹션 */}
      <section className="relative min-h-screen flex items-center justify-center overflow-hidden pt-14 sm:pt-16" id="home">
        {/* 반응형 배경 이미지 */}
        <div className="absolute inset-0 z-0 overflow-hidden">
          <Image 
            src="/images/background.png" 
            alt="배경 이미지" 
            fill
            className="object-cover"
            priority
          />
        </div>

        {/* 반응형 오버레이 그라데이션 */}
        <div className="absolute inset-0 bg-gradient-to-t from-black/30 via-black/20 to-black/10 z-10" />

        {/* 반응형 메인 콘텐츠 */}
        <div className="relative z-20 text-center text-white px-4 sm:px-6 lg:px-8 max-w-6xl mx-auto">
          {/* 반응형 게임 타이틀 */}
          <div className="mb-6 sm:mb-8 lg:mb-12">
            {/* 로고 이미지 */}
            <div className="flex justify-center mb-2 sm:mb-3 lg:mb-4 -mt-8 sm:-mt-12 lg:-mt-16">
              <Image 
                src="/images/logo_new.png" 
                alt="게임 로고" 
                width={400}
                height={400}
                className="w-64 h-64 sm:w-72 sm:h-72 md:w-80 md:h-80 lg:w-96 lg:h-96 xl:w-[28rem] xl:h-[28rem] object-contain drop-shadow-lg"
              />
            </div>
          </div>

          {/* 반응형 게임 설명 */}
          <p className="text-sm sm:text-base md:text-lg lg:text-xl mb-6 sm:mb-8 lg:mb-12 text-yellow-600 max-w-3xl mx-auto text-pretty drop-shadow-lg leading-relaxed" style={{ fontFamily: 'Tway Sky, sans-serif', textShadow: '2px 2px 0px #7E3D0D, -2px -2px 0px #7E3D0D, 2px -2px 0px #7E3D0D, -2px 2px 0px #7E3D0D, 0px 2px 0px #7E3D0D, 0px -2px 0px #7E3D0D, 2px 0px 0px #7E3D0D, -2px 0px 0px #7E3D0D' }}>
            강력한 마법을 사용하여 대마법사를 향해 나아가보세요!
          </p>

          {/* 반응형 액션 버튼 */}
          <div className="flex flex-col sm:flex-row gap-4 sm:gap-6 justify-center items-center">
            <a 
              href="https://www.ssafy.com/ksp/jsp/swp/swpMain.jsp" 
              target="_blank" 
              rel="noopener noreferrer"
              className="hover:scale-105 transition-transform duration-200 cursor-pointer relative inline-block"
            >
              <Image 
                src="/images/Button_Green.Png" 
                alt="바로 다운로드" 
                width={300}
                height={60}
                className="w-64 h-12 sm:w-72 sm:h-14 md:w-80 md:h-16 lg:w-96 lg:h-20 object-contain"
              />
              <span 
                className="absolute top-1/2 left-1/2 transform -translate-x-1/2 -translate-y-1/2 font-bold text-sm sm:text-base md:text-lg lg:text-xl"
                style={{ fontFamily: 'Tway Sky, sans-serif', color: '#025839' }}
              >
                다운로드
              </span>
            </a>
          </div>
        </div>

        {/* 반응형 스크롤 인디케이터 */}
        {/* <div className="absolute bottom-4 sm:bottom-6 lg:bottom-8 left-1/2 transform -translate-x-1/2 z-20">
          <div className="animate-bounce">
            <Image 
              src="/images/scroll-next.png" 
              alt="스크롤 인디케이터" 
              width={48}
              height={80}
              className="w-8 h-12 sm:w-10 sm:h-16 lg:w-12 lg:h-20"
            />
          </div>
        </div> */}
       </section>

       {/* 반응형 게임 특징 섹션 */}
       {/* <section className="py-12 sm:py-16 lg:py-20 px-4 sm:px-6 lg:px-8" id="features">
         <div className="max-w-6xl mx-auto">
           <div className="text-center mb-8 sm:mb-12 lg:mb-16">
             <div className="inline-flex items-center px-3 py-1 rounded-full bg-secondary/10 text-secondary text-sm font-medium mb-4">
               게임 특징
             </div>
             <h2 className="text-2xl sm:text-3xl md:text-4xl lg:text-5xl font-bold mb-4 sm:mb-6 text-balance">
               차원이 다른 액션 경험
             </h2>
             <p className="text-base sm:text-lg text-muted-foreground max-w-3xl mx-auto text-pretty leading-relaxed">
               혁신적인 전투 시스템과 아름다운 오픈월드에서 펼쳐지는 당신만의 모험 이야기를 만들어보세요.
             </p>
           </div>

           반응형 특징 카드들
           <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6 sm:gap-8">
             <div className="p-6 sm:p-8 text-center hover:shadow-lg transition-all duration-300 bg-card border border-border rounded-lg">
               <div className="w-12 h-12 sm:w-16 sm:h-16 bg-primary/10 rounded-full flex items-center justify-center mx-auto mb-4 sm:mb-6">
                 <div className="w-6 h-6 sm:w-8 sm:h-8 bg-primary rounded-full"></div>
               </div>
               <h3 className="text-lg sm:text-xl font-bold mb-3 sm:mb-4">역동적인 전투</h3>
               <p className="text-sm sm:text-base text-muted-foreground text-pretty leading-relaxed">
                 유연한 콤보 시스템과 다양한 무기로 자신만의 전투 스타일을 만들어보세요.
               </p>
             </div>

             <div className="p-6 sm:p-8 text-center hover:shadow-lg transition-all duration-300 bg-card border border-border rounded-lg">
               <div className="w-12 h-12 sm:w-16 sm:h-16 bg-secondary/10 rounded-full flex items-center justify-center mx-auto mb-4 sm:mb-6">
                 <div className="w-6 h-6 sm:w-8 sm:h-8 bg-secondary rounded-full"></div>
               </div>
               <h3 className="text-lg sm:text-xl font-bold mb-3 sm:mb-4">광활한 오픈월드</h3>
               <p className="text-sm sm:text-base text-muted-foreground text-pretty leading-relaxed">
                 끝없이 펼쳐진 세계를 자유롭게 탐험하며 숨겨진 비밀들을 발견하세요.
               </p>
             </div>

             <div className="p-6 sm:p-8 text-center hover:shadow-lg transition-all duration-300 bg-card border border-border rounded-lg sm:col-span-2 lg:col-span-1">
               <div className="w-12 h-12 sm:w-16 sm:h-16 bg-accent/10 rounded-full flex items-center justify-center mx-auto mb-4 sm:mb-6">
                 <div className="w-6 h-6 sm:w-8 sm:h-8 bg-accent rounded-full"></div>
               </div>
               <h3 className="text-lg sm:text-xl font-bold mb-3 sm:mb-4">협동 플레이</h3>
               <p className="text-sm sm:text-base text-muted-foreground text-pretty leading-relaxed">
                 친구들과 함께 강력한 보스에 도전하고 특별한 보상을 획득하세요.
               </p>
             </div>
           </div>
         </div>
       </section>

       반응형 CTA 섹션
       <section className="py-12 sm:py-16 lg:py-20 bg-gradient-to-r from-primary/5 via-secondary/5 to-accent/5">
         <div className="max-w-4xl mx-auto text-center px-4 sm:px-6 lg:px-8">
           <h2 className="text-2xl sm:text-3xl md:text-4xl lg:text-5xl font-bold mb-4 sm:mb-6 text-balance">
             모험이 당신을 기다립니다
           </h2>
           <p className="text-base sm:text-lg text-muted-foreground mb-6 sm:mb-8 max-w-2xl mx-auto text-pretty leading-relaxed">
             지금 바로 워더링 웨이브의 세계로 뛰어들어 잊을 수 없는 모험을 시작하세요.
           </p>
           <div className="flex flex-col sm:flex-row gap-4 justify-center">
             <a 
               href="https://www.ssafy.com/ksp/jsp/swp/swpMain.jsp" 
               target="_blank" 
               rel="noopener noreferrer"
               className="inline-flex items-center justify-center px-6 py-3 sm:px-8 sm:py-4 bg-primary hover:bg-primary/90 text-primary-foreground text-base sm:text-lg font-semibold rounded-lg transition-colors duration-200"
             >
               무료로 시작하기
             </a>
             <button className="inline-flex items-center justify-center px-6 py-3 sm:px-8 sm:py-4 border border-border bg-transparent hover:bg-accent text-base sm:text-lg font-semibold rounded-lg transition-colors duration-200">
               트레일러 보기
             </button>
           </div>
         </div>
       </section>

       반응형 푸터
       <footer className="py-8 sm:py-12 border-t border-border">
         <div className="max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 text-center">
           <div className="mb-6 sm:mb-8">
             <h3 className="text-xl sm:text-2xl font-bold mb-2">낙제생이지만 마법은 쓰고 싶어</h3>
             <p className="text-sm sm:text-base text-muted-foreground">© 2024 Magic Adventure. All rights reserved.</p>
           </div>

           반응형 플랫폼 링크들
           <div className="flex flex-wrap justify-center gap-2 sm:gap-4 text-xs sm:text-sm text-muted-foreground">
             <a href="#" className="hover:text-primary transition-colors px-2 py-1">
               PC
             </a>
             <span className="hidden sm:inline">•</span>
             <a href="#" className="hover:text-primary transition-colors px-2 py-1">
               모바일
             </a>
             <span className="hidden sm:inline">•</span>
             <a href="#" className="hover:text-primary transition-colors px-2 py-1">
               PlayStation
             </a>
             <span className="hidden sm:inline">•</span>
             <a href="#" className="hover:text-primary transition-colors px-2 py-1">
               개인정보처리방침
             </a>
             <span className="hidden sm:inline">•</span>
             <a href="#" className="hover:text-primary transition-colors px-2 py-1">
               이용약관
             </a>
           </div>
         </div>
       </footer> */}
    </div>
  )
}
