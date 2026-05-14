pipeline {
  agent any

  environment {
    UNITY_IMAGE   = 'unityci/editor:ubuntu-6000.2.2f1-linux-il2cpp'
    PROJECT_PATH  = './clients/unity'     

    DEPLOY_HOST = 'ubuntu@j13e204.p.ssafy.io'
    DEPLOY_PATH = '/home/ubuntu/app'
    SSH_KEY_ID = 'ec2-ssh-key-ubuntu'

    BUILD_DIR     = 'Build/LinuxServer'
  }

  options {
    timestamps()
    disableConcurrentBuilds()
  }

  stages {
    stage('Checkout') {
      steps { checkout scm }
    }

    stage('Unity Headless Build (Linux Server)') {
      steps {
        sh """
          mkdir -p ${BUILD_DIR}
          docker run --rm \
            -v "\$PWD:/workspace" \
            -w "/workspace/${PROJECT_PATH}" \
            ${UNITY_IMAGE} \
            unity-editor \
              -batchmode -nographics -quit \
              -logFile - \
              -executeMethod BuildScripts.BuildLinuxHeadless

          test -f ${BUILD_DIR}/Server.x86_64
          chmod +x ${BUILD_DIR}/Server.x86_64 || true
        """
      }
    }

    stage('Archive Build (optional)') {
      steps {
        archiveArtifacts artifacts: "${BUILD_DIR}/**", fingerprint: true
      }
    }

    stage('Sync to EC2 (rsync)') {
      steps {
        sshagent (credentials: [env.SSH_KEY_ID]) {
          sh """
            ssh -o StrictHostKeyChecking=no ${DEPLOY_HOST} 'mkdir -p ${DEPLOY_PATH}'
            # 레포 전체 + Unity 빌드 산출물 동기화 (불필요/민감 폴더 제외)
            rsync -avz --delete \
              --exclude 'jenkins_home' \
              --exclude '.git' \
              --exclude '.idea' \
              --exclude '.vscode' \
              -e "ssh -o StrictHostKeyChecking=no" \
              ./ ${DEPLOY_HOST}:${DEPLOY_PATH}/
          """
        }
      }
    }

    stage('Compose Build & Up on EC2') {
      steps {
        sshagent (credentials: [env.SSH_KEY_ID]) {
          sh """
            ssh -o StrictHostKeyChecking=no ${DEPLOY_HOST} '
              set -e
              cd ${DEPLOY_PATH}/infra/compose

              # .env 파일은 EC2에 미리 배치되어 있어야 합니다. (시크릿 값 포함)
              test -f .env || (echo ".env not found in infra/compose" && exit 1)

              # 최신 베이스 이미지 pull + 로컬 Dockerfile 빌드
              docker compose build --pull

              # 기동/재기동
              docker compose up -d

              # 상태 확인
              docker compose ps
            '
          """
        }
      }
    }

    stage('Health Check') {
      steps {
        sshagent (credentials: [env.SSH_KEY_ID]) {
          sh """
            ssh -o StrictHostKeyChecking=no ${DEPLOY_HOST} '
              # backend 헬스
              curl -fsS http://localhost:80/health || (echo "backend health failed" && exit 1)

              # unity-host 헬스: compose에 있는 파일 헬스체크 기준(/logs/ready) 확인
              docker compose ls >/dev/null 2>&1 || cd ${DEPLOY_PATH}/infra/compose
              cd ${DEPLOY_PATH}/infra/compose
              docker compose ps unity_headless_host || true

              # 로그 몇 줄 출력 (트러블슈팅에 도움)
              docker logs --tail=100 unity_headless_host || true
            '
          """
        }
      }
    }

    // 필요하면 Windows 에이전트에서 클라이언트 .exe 빌드 스테이지 추가
    // stage('Build Client (.exe)') { ... }
  }

  post {
    always {
      sh 'ls -al ${BUILD_DIR} || true'
    }
  }
}
