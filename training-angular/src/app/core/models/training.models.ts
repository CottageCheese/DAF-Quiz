export interface TrainingListViewModel {
  id: number;
  title: string;
  description: string | null;
  questionCount: number;
  attemptCount: number;
  createdAt: string;
}

export interface TrainingAnswerViewModel {
  answerId: number;
  text: string;
}

export interface TrainingQuestionViewModel {
  questionId: number;
  text: string;
  displayOrder: number;
  answers: TrainingAnswerViewModel[];
}

export interface TakeTrainingViewModel {
  attemptId: number;
  trainingId: number;
  trainingTitle: string;
  totalQuestions: number;
  questions: TrainingQuestionViewModel[];
}

export interface QuestionAnswerSelection {
  questionId: number;
  selectedAnswerId: number;
}

export interface ResultAnswerViewModel {
  questionText: string;
  selectedAnswerText: string;
  correctAnswerText: string;
  isCorrect: boolean;
}

export interface TrainingResultViewModel {
  attemptId: number;
  trainingTitle: string;
  score: number;
  totalQuestions: number;
  percentage: number;
  grade: string;
  answers: ResultAnswerViewModel[];
}

export interface UserAttemptHistoryViewModel {
  attemptId: number;
  trainingTitle: string;
  score: number;
  totalQuestions: number;
  percentage: number;
  grade: string;
  completedAt: string;
}
