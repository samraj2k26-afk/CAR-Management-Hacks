import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';

@Component({
  imports: [RouterLink],
  selector: 'app-car-review',
  template: `
    <main class="review-page">
      <a routerLink="/approver/dashboard">Back to approver dashboard</a>
      <h1>Review CAR</h1>
      <p>CAR ID: <strong>{{ carId }}</strong></p>
      <p>Review details are not available until the CAR review API and page are implemented.</p>
    </main>
  `,
  styles: [`.review-page { color: #0f172a; font-family: inherit; margin: 3rem auto; max-width: 48rem; padding: 1.5rem; } .review-page a { color: #1754a3; }`],
})
export class CarReviewComponent {
  public readonly carId = inject(ActivatedRoute).snapshot.paramMap.get('id');
}
