<template>
  <div class="flashcard-container">
    <div class="flashcard-header">
      <h2 class="title">
        <i class="fas fa-bug me-2"></i>
        Problem Flashcards
      </h2>
      <div class="stats">
        <span class="badge bg-danger me-2">{{ totalProblems }} Issues</span>
        <span class="badge bg-success">{{ solvedProblems }} Fixed</span>
      </div>
    </div>

    <div class="flashcard-grid">
      <div 
        v-for="(problem, index) in problems" 
        :key="problem.id"
        class="flashcard"
        :class="{ 
          'flipped': problem.showSolution, 
          'solved': problem.status === 'solved',
          'warning': problem.type === 'warning',
          'error': problem.type === 'error'
        }"
        @click="toggleCard(index)"
      >
        <!-- Front of the card (Problem) -->
        <div class="flashcard-front">
          <div class="card-header">
            <div class="problem-type">
              <i :class="getProblemIcon(problem.type)"></i>
              {{ problem.type.toUpperCase() }}
            </div>
            <div class="problem-status">
              <span 
                class="status-badge" 
                :class="problem.status"
              >
                {{ problem.status }}
              </span>
            </div>
          </div>
          
          <div class="card-body">
            <h5 class="problem-title">{{ problem.title }}</h5>
            <p class="problem-description">{{ problem.description }}</p>
            
            <div class="problem-details">
              <div class="detail-item">
                <i class="fas fa-file-code me-1"></i>
                <span>{{ problem.file }}</span>
              </div>
              <div class="detail-item" v-if="problem.line">
                <i class="fas fa-map-marker-alt me-1"></i>
                <span>Line {{ problem.line }}</span>
              </div>
              <div class="detail-item">
                <i class="fas fa-code me-1"></i>
                <span>{{ problem.code }}</span>
              </div>
            </div>
          </div>
          
          <div class="card-footer">
            <small class="text-muted">
              <i class="fas fa-mouse-pointer me-1"></i>
              Click to see solution
            </small>
          </div>
        </div>

        <!-- Back of the card (Solution) -->
        <div class="flashcard-back">
          <div class="card-header">
            <div class="solution-header">
              <i class="fas fa-lightbulb me-2"></i>
              Solution
            </div>
            <button 
              class="btn btn-sm btn-outline-success"
              @click.stop="markAsSolved(index)"
              v-if="problem.status !== 'solved'"
            >
              <i class="fas fa-check me-1"></i>
              Mark as Fixed
            </button>
          </div>
          
          <div class="card-body">
            <h5 class="solution-title">{{ problem.solution.title }}</h5>
            <p class="solution-description">{{ problem.solution.description }}</p>
            
            <div class="solution-steps" v-if="problem.solution.steps">
              <h6><i class="fas fa-list-ol me-2"></i>Steps to Fix:</h6>
              <ol>
                <li v-for="step in problem.solution.steps" :key="step">
                  {{ step }}
                </li>
              </ol>
            </div>
            
            <div class="code-example" v-if="problem.solution.code">
              <h6><i class="fas fa-code me-2"></i>Code Fix:</h6>
              <pre><code>{{ problem.solution.code }}</code></pre>
            </div>
          </div>
          
          <div class="card-footer">
            <small class="text-muted">
              <i class="fas fa-mouse-pointer me-1"></i>
              Click to see problem again
            </small>
          </div>
        </div>
      </div>
    </div>

    <!-- Control Panel -->
    <div class="control-panel">
      <button 
        class="btn btn-primary me-2"
        @click="showAllProblems"
      >
        <i class="fas fa-eye me-1"></i>
        Show All Problems
      </button>
      <button 
        class="btn btn-success me-2"
        @click="showAllSolutions"
      >
        <i class="fas fa-lightbulb me-1"></i>
        Show All Solutions
      </button>
      <button 
        class="btn btn-warning me-2"
        @click="resetAll"
      >
        <i class="fas fa-refresh me-1"></i>
        Reset All
      </button>
      <button 
        class="btn btn-info"
        @click="filterByType"
      >
        <i class="fas fa-filter me-1"></i>
        Filter: {{ currentFilter }}
      </button>
    </div>
  </div>
</template>

<script>
export default {
  name: 'ProblemFlashcard',
  data() {
    return {
      currentFilter: 'all',
      problems: [
        {
          id: 1,
          type: 'error',
          status: 'solved',
          title: 'Process File Lock Error',
          description: 'Could not copy apphost.exe because it is being used by another process',
          file: 'shortenerURL_vibing.exe',
          line: null,
          code: 'MSB3027',
          showSolution: false,
          solution: {
            title: 'Kill Running Process',
            description: 'The application was still running, preventing the build from completing.',
            steps: [
              'Open Task Manager or use command line',
              'Find the running shortenerURL_vibing.exe process',
              'Terminate the process using taskkill command',
              'Rebuild the project'
            ],
            code: 'taskkill /F /IM shortenerURL_vibing.exe'
          }
        },
        {
          id: 2,
          type: 'warning',
          status: 'solved',
          title: 'Unused Exception Variable',
          description: 'The variable "ex" is declared but never used in catch blocks',
          file: 'AccountController.cs',
          line: 60,
          code: 'CS0168',
          showSolution: false,
          solution: {
            title: 'Remove Unused Parameter',
            description: 'Remove the exception parameter name if it\'s not being used in the catch block.',
            steps: [
              'Locate the catch block with unused exception variable',
              'Change "catch (Exception ex)" to "catch (Exception)"',
              'Rebuild the project'
            ],
            code: `// Before:
catch (Exception ex)
{
    ModelState.AddModelError("", "An error occurred.");
}

// After:
catch (Exception)
{
    ModelState.AddModelError("", "An error occurred.");
}`
          }
        },
        {
          id: 3,
          type: 'warning',
          status: 'solved',
          title: 'Null Reference Warning',
          description: 'Possible null reference argument for parameter "address" in MailAddress constructor',
          file: 'EmailService.cs',
          line: 86,
          code: 'CS8604',
          showSolution: false,
          solution: {
            title: 'Add Null Coalescing Operator',
            description: 'Provide a default value using the null coalescing operator to prevent null references.',
            steps: [
              'Locate the variable assignment causing the warning',
              'Add null coalescing operator (??) with default value',
              'Test the functionality to ensure it works correctly'
            ],
            code: `// Before:
var fromEmail = _configuration["EmailSettings:FromEmail"];

// After:
var fromEmail = _configuration["EmailSettings:FromEmail"] ?? "";`
          }
        },
        {
          id: 4,
          type: 'error',
          status: 'solved',
          title: 'CSS Keyframes Syntax Error',
          description: 'Razor syntax conflict with CSS @keyframes in JavaScript template literals',
          file: 'EmailVerified.cshtml',
          line: 120,
          code: 'CS0103',
          showSolution: false,
          solution: {
            title: 'Escape @ Symbol in Template Literals',
            description: 'Use @@ to escape the @ symbol in Razor views when writing CSS keyframes in JavaScript.',
            steps: [
              'Find the @keyframes declarations in JavaScript template literals',
              'Replace @ with @@ to escape Razor syntax',
              'Ensure CSS animations still work correctly'
            ],
            code: `// Before:
style.textContent = \`
  @keyframes slideIn { ... }
\`;

// After:
style.textContent = \`
  @@keyframes slideIn { ... }
\`;`
          }
        }
      ]
    }
  },
  computed: {
    totalProblems() {
      return this.problems.length;
    },
    solvedProblems() {
      return this.problems.filter(p => p.status === 'solved').length;
    },
    filteredProblems() {
      if (this.currentFilter === 'all') return this.problems;
      return this.problems.filter(p => p.type === this.currentFilter);
    }
  },
  methods: {
    toggleCard(index) {
      this.problems[index].showSolution = !this.problems[index].showSolution;
    },
    markAsSolved(index) {
      this.problems[index].status = 'solved';
      this.$forceUpdate();
    },
    getProblemIcon(type) {
      const icons = {
        error: 'fas fa-times-circle text-danger',
        warning: 'fas fa-exclamation-triangle text-warning',
        info: 'fas fa-info-circle text-info'
      };
      return icons[type] || 'fas fa-question-circle';
    },
    showAllProblems() {
      this.problems.forEach(problem => {
        problem.showSolution = false;
      });
    },
    showAllSolutions() {
      this.problems.forEach(problem => {
        problem.showSolution = true;
      });
    },
    resetAll() {
      this.problems.forEach(problem => {
        problem.showSolution = false;
        problem.status = 'pending';
      });
    },
    filterByType() {
      const filters = ['all', 'error', 'warning', 'info'];
      const currentIndex = filters.indexOf(this.currentFilter);
      this.currentFilter = filters[(currentIndex + 1) % filters.length];
    }
  }
}
</script>

<style scoped>
.flashcard-container {
  max-width: 1200px;
  margin: 0 auto;
  padding: 20px;
  font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
}

.flashcard-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 30px;
  padding: 20px;
  background: linear-gradient(135deg, #667eea 0%, #764ba2 100%);
  color: white;
  border-radius: 15px;
  box-shadow: 0 10px 30px rgba(0,0,0,0.2);
}

.title {
  margin: 0;
  font-size: 2rem;
  font-weight: 700;
}

.stats .badge {
  font-size: 0.9rem;
  padding: 8px 12px;
}

.flashcard-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(400px, 1fr));
  gap: 25px;
  margin-bottom: 30px;
}

.flashcard {
  position: relative;
  width: 100%;
  height: 350px;
  cursor: pointer;
  perspective: 1000px;
  transition: transform 0.3s ease;
}

.flashcard:hover {
  transform: translateY(-5px);
}

.flashcard-front,
.flashcard-back {
  position: absolute;
  width: 100%;
  height: 100%;
  backface-visibility: hidden;
  transition: transform 0.6s ease;
  border-radius: 15px;
  box-shadow: 0 8px 25px rgba(0,0,0,0.15);
  background: white;
  display: flex;
  flex-direction: column;
}

.flashcard-back {
  transform: rotateY(180deg);
}

.flashcard.flipped .flashcard-front {
  transform: rotateY(180deg);
}

.flashcard.flipped .flashcard-back {
  transform: rotateY(0deg);
}

.flashcard.error {
  border-left: 5px solid #dc3545;
}

.flashcard.warning {
  border-left: 5px solid #ffc107;
}

.flashcard.solved {
  border-left: 5px solid #28a745;
  opacity: 0.8;
}

.card-header {
  padding: 15px 20px;
  border-bottom: 1px solid #e9ecef;
  display: flex;
  justify-content: space-between;
  align-items: center;
  background: #f8f9fa;
  border-radius: 15px 15px 0 0;
}

.problem-type {
  font-weight: 700;
  font-size: 0.9rem;
  display: flex;
  align-items: center;
}

.status-badge {
  padding: 4px 8px;
  border-radius: 12px;
  font-size: 0.8rem;
  font-weight: 600;
  text-transform: uppercase;
}

.status-badge.solved {
  background: #d4edda;
  color: #155724;
}

.status-badge.pending {
  background: #fff3cd;
  color: #856404;
}

.card-body {
  padding: 20px;
  flex: 1;
  overflow-y: auto;
}

.problem-title,
.solution-title {
  font-size: 1.2rem;
  font-weight: 600;
  margin-bottom: 10px;
  color: #2c3e50;
}

.problem-description,
.solution-description {
  color: #6c757d;
  margin-bottom: 15px;
  line-height: 1.5;
}

.problem-details {
  background: #f8f9fa;
  padding: 15px;
  border-radius: 8px;
  margin-top: 15px;
}

.detail-item {
  display: flex;
  align-items: center;
  margin-bottom: 8px;
  font-size: 0.9rem;
  color: #495057;
}

.detail-item:last-child {
  margin-bottom: 0;
}

.solution-steps {
  margin: 15px 0;
}

.solution-steps h6 {
  color: #495057;
  font-weight: 600;
}

.solution-steps ol {
  padding-left: 20px;
}

.solution-steps li {
  margin-bottom: 5px;
  color: #6c757d;
}

.code-example {
  margin: 15px 0;
}

.code-example h6 {
  color: #495057;
  font-weight: 600;
}

.code-example pre {
  background: #2d3748;
  color: #e2e8f0;
  padding: 15px;
  border-radius: 8px;
  font-size: 0.85rem;
  overflow-x: auto;
  margin: 10px 0;
}

.card-footer {
  padding: 10px 20px;
  background: #f8f9fa;
  border-top: 1px solid #e9ecef;
  border-radius: 0 0 15px 15px;
  text-align: center;
}

.solution-header {
  display: flex;
  align-items: center;
  font-weight: 700;
  color: #28a745;
}

.control-panel {
  display: flex;
  justify-content: center;
  flex-wrap: wrap;
  gap: 10px;
  padding: 20px;
  background: #f8f9fa;
  border-radius: 15px;
  box-shadow: 0 4px 15px rgba(0,0,0,0.1);
}

.btn {
  border-radius: 8px;
  font-weight: 500;
  transition: all 0.3s ease;
}

.btn:hover {
  transform: translateY(-2px);
}

/* Responsive Design */
@media (max-width: 768px) {
  .flashcard-grid {
    grid-template-columns: 1fr;
  }
  
  .flashcard-header {
    flex-direction: column;
    text-align: center;
    gap: 15px;
  }
  
  .control-panel {
    flex-direction: column;
    align-items: center;
  }
  
  .control-panel .btn {
    width: 200px;
  }
}

/* Animation for new cards */
@keyframes slideInUp {
  from {
    opacity: 0;
    transform: translateY(30px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

.flashcard {
  animation: slideInUp 0.5s ease-out;
}
</style> 