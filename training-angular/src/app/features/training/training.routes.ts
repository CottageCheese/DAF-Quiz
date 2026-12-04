import { Routes } from '@angular/router';
import { TrainingListComponent } from './training-list/training-list.component';
import { TakeTrainingComponent } from './take-training/take-training.component';
import { TrainingResultComponent } from './training-result/training-result.component';

export const TRAINING_ROUTES: Routes = [
  { path: '', component: TrainingListComponent },
  { path: ':trainingId/take', component: TakeTrainingComponent },
  { path: 'attempts/:attemptId/result', component: TrainingResultComponent }
];
