using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BombermanGame
{
    public partial class MainWindow : Window
    {
        const int TILE_SIZE = 40;
        const int ROWS = 11;
        const int COLS = 15;

        Image player;
        List<Image> enemies = new();
        List<Image> blocks = new();
        List<Image> bombs = new();
        List<Image> explosions = new();
        Image finish;

        DispatcherTimer gameTimer;
        Random rand = new();

        public MainWindow()
        {
            InitializeComponent();
            InitLevel();

            gameTimer = new DispatcherTimer();
            gameTimer.Interval = TimeSpan.FromMilliseconds(100);
            gameTimer.Tick += GameLoop;
            gameTimer.Start();
        }

        void InitLevel()
        {
            // Draw walls and blocks
            for (int y = 0; y < ROWS; y++)
            {
                for (int x = 0; x < COLS; x++)
                {
                    if (y == 0 || y == ROWS - 1 || x == 0 || x == COLS - 1 || (x % 2 == 0 && y % 2 == 0))
                    {
                        CreateTile("wall.png", x, y);
                    }
                    else if (rand.Next(100) < 25)
                    {
                        var block = CreateTile("block.png", x, y);
                        blocks.Add(block);
                    }
                }
            }

            // Player
            player = CreateTile("player.png", 1, 1);

            // Enemy
            var enemy = CreateTile("enemy.png", COLS - 2, ROWS - 2);
            enemies.Add(enemy);

            // Finish line
            finish = CreateTile("finish.png", COLS - 2, 1);
        }

        Image CreateTile(string file, int x, int y)
        {
            var img = new Image();
            img.Source = new BitmapImage(new Uri("pack://application:,,,/Images/" + file, UriKind.Absolute));

            img.Width = TILE_SIZE;
            img.Height = TILE_SIZE;
            Canvas.SetLeft(img, x * TILE_SIZE);
            Canvas.SetTop(img, y * TILE_SIZE);
            GameCanvas.Children.Add(img);
            return img;
        }

        void GameLoop(object sender, EventArgs e)
        {
            // Simple enemy AI: random small moves
            foreach (var enemy in enemies.ToList())
            {
                int dir = rand.Next(4);
                int dx = 0, dy = 0;
                if (dir == 0) dx = 1;
                else if (dir == 1) dx = -1;
                else if (dir == 2) dy = 1;
                else dy = -1;

                MoveObject(enemy, dx, dy);
            }

            // Explosion timer updates handled here (could extend later)
        }

        void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            int dx = 0, dy = 0;
            switch (e.Key)
            {
                case System.Windows.Input.Key.Up:
                    dy = -1; break;
                case System.Windows.Input.Key.Down:
                    dy = 1; break;
                case System.Windows.Input.Key.Left:
                    dx = -1; break;
                case System.Windows.Input.Key.Right:
                    dx = 1; break;
                case System.Windows.Input.Key.Space:
                    PlaceBomb();
                    return;
            }

            MoveObject(player, dx, dy);
            CheckCollisions();
        }

        void MoveObject(Image obj, int dx, int dy)
        {
            double x = Canvas.GetLeft(obj);
            double y = Canvas.GetTop(obj);
            double newX = x + dx * TILE_SIZE;
            double newY = y + dy * TILE_SIZE;

            if (!IsBlocked(newX, newY))
            {
                Canvas.SetLeft(obj, newX);
                Canvas.SetTop(obj, newY);
            }
        }

        bool IsBlocked(double x, double y)
        {
            Rect r = new Rect(x, y, TILE_SIZE, TILE_SIZE);
            foreach (UIElement element in GameCanvas.Children)
            {
                if (element is Image img)
                {
                    string name = ((BitmapImage)img.Source).UriSource.ToString();
                    if (name.Contains("wall.png") || name.Contains("block.png"))
                    {
                        Rect wallRect = new Rect(Canvas.GetLeft(img), Canvas.GetTop(img), TILE_SIZE, TILE_SIZE);
                        if (r.IntersectsWith(wallRect)) return true;
                    }
                }
            }
            return false;
        }

        void PlaceBomb()
        {
            var x = Math.Round(Canvas.GetLeft(player) / TILE_SIZE);
            var y = Math.Round(Canvas.GetTop(player) / TILE_SIZE);

            var bomb = CreateTile("bomb.png", (int)x, (int)y);
            bombs.Add(bomb);

            DispatcherTimer fuse = new();
            fuse.Interval = TimeSpan.FromSeconds(2);
            fuse.Tick += (s, e) =>
            {
                fuse.Stop();
                Explode(bomb);
            };
            fuse.Start();
        }

        void Explode(Image bomb)
        {
            GameCanvas.Children.Remove(bomb);
            bombs.Remove(bomb);
            double bx = Canvas.GetLeft(bomb);
            double by = Canvas.GetTop(bomb);

            List<Point> explosionPoints = new() { new Point(bx, by) };
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            for (int i = 0; i < 4; i++)
            {
                double ex = bx + dx[i] * TILE_SIZE;
                double ey = by + dy[i] * TILE_SIZE;
                if (!IsBlocked(ex, ey))
                    explosionPoints.Add(new Point(ex, ey));
            }

            foreach (var p in explosionPoints)
            {
                var fire = CreateTile("bomb.png", (int)(p.X / TILE_SIZE), (int)(p.Y / TILE_SIZE));
                fire.Opacity = 0.6;
                explosions.Add(fire);
            }

            // Explosion disappears
            DispatcherTimer t = new();
            t.Interval = TimeSpan.FromMilliseconds(500);
            t.Tick += (s, e) =>
            {
                t.Stop();
                foreach (var ex in explosions.ToList())
                {
                    GameCanvas.Children.Remove(ex);
                    explosions.Remove(ex);
                }
                CheckCollisions();
            };
            t.Start();
        }

        void CheckCollisions()
        {
            Rect playerRect = new Rect(Canvas.GetLeft(player), Canvas.GetTop(player), TILE_SIZE, TILE_SIZE);

            // Finish line
            Rect finishRect = new Rect(Canvas.GetLeft(finish), Canvas.GetTop(finish), TILE_SIZE, TILE_SIZE);
            if (playerRect.IntersectsWith(finishRect))
            {
                MessageBox.Show("🎉 Level Complete!");
                Application.Current.Shutdown();
            }

            // Enemy collision
            foreach (var enemy in enemies)
            {
                Rect enemyRect = new Rect(Canvas.GetLeft(enemy), Canvas.GetTop(enemy), TILE_SIZE, TILE_SIZE);
                if (playerRect.IntersectsWith(enemyRect))
                {
                    MessageBox.Show("💀 You were caught!");
                    Application.Current.Shutdown();
                }
            }

            // Explosion collision
            foreach (var fire in explosions)
            {
                Rect fireRect = new Rect(Canvas.GetLeft(fire), Canvas.GetTop(fire), TILE_SIZE, TILE_SIZE);
                if (playerRect.IntersectsWith(fireRect))
                {
                    MessageBox.Show("💥 You were blown up!");
                    Application.Current.Shutdown();
                }
            }
        }
    }
}
