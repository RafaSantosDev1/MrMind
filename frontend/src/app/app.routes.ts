import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    title: 'Explorar Ideias — MrMind',
    loadComponent: () =>
      import('./features/explore/explore-page.component').then((m) => m.ExplorePageComponent),
  },
  {
    path: 'submit',
    title: 'Submeter Ideia — MrMind',
    loadComponent: () =>
      import('./features/submit-idea/submit-idea-page.component').then(
        (m) => m.SubmitIdeaPageComponent
      ),
  },
  {
    path: 'ideas/:id',
    title: 'Detalhe da Ideia — MrMind',
    loadComponent: () =>
      import('./features/idea-detail/idea-detail-page.component').then(
        (m) => m.IdeaDetailPageComponent
      ),
  },
  {
    path: 'privacidade',
    title: 'Política de Privacidade — MrMind',
    loadComponent: () =>
      import('./features/legal/privacy-page.component').then((m) => m.PrivacyPageComponent),
  },
  {
    path: 'cookies',
    title: 'Política de Cookies — MrMind',
    loadComponent: () =>
      import('./features/legal/cookies-page.component').then((m) => m.CookiesPageComponent),
  },
  {
    path: 'termos',
    title: 'Termos de Utilização — MrMind',
    loadComponent: () =>
      import('./features/legal/terms-page.component').then((m) => m.TermsPageComponent),
  },
  {
    path: '**',
    redirectTo: '',
  },
];
