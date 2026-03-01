using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;

/**
 * This template file is created for ASU CSE445 Distributed SW Dev Assignment 2.
 * Please do not modify or delete any existing class/variable/method names. However, you can add more variables and functions.
 * Uploading this file directly will not pass the autograder's compilation check, resulting in a grade of 0.
 * **/

namespace ConsoleApp1
{
    //delegate declaration for creating events
    public delegate void PriceCutEvent(double roomPrice, Thread agentThread);
    public delegate void OrderProcessEvent(Order order, double orderAmount);
    public delegate void OrderCreationEvent();

    public class MainClass
    {
        public static MultiCellBuffer buffer;
        public static Thread[] travelAgentThreads;
        public static bool hotelThreadRunning = true;
        public static void Main(string[] args)
        {

            Console.WriteLine("Inside Main");
            buffer = new MultiCellBuffer();

            Hotel hotel = new Hotel();
            TravelAgent travelAgent = new TravelAgent();

            Thread hotelThread = new Thread(new ThreadStart(hotel.hotelFun));
            hotelThread.Start();

            Hotel.PriceCut += new PriceCutEvent(travelAgent.agentOrder);
            Console.WriteLine("Price cut event has been subscribed");
            TravelAgent.orderCreation += new OrderCreationEvent(hotel.takeOrder);
            Console.WriteLine("Order creation event has been subscribed");
            OrderProcessing.OrderProcess += new OrderProcessEvent(travelAgent.orderProcessConfirm);
            Console.WriteLine("Order process event has been subscribed");

            travelAgentThreads = new Thread[5];
            for (int i = 0; i < 5; i++)
            {
                Console.WriteLine("Creating  travel agent thread {0}", (i + 1));
                travelAgentThreads[i] = new Thread(travelAgent.agentFun);
                travelAgentThreads[i].Name = (i + 1).ToString();
                travelAgentThreads[i].Start();
            }
        }
    }

    public class MultiCellBuffer
    {
        // Each cell can contain an order object
        private const int bufferSize = 3; //buffer size
        private int usedCells = 0;
        private Order[] multiCells; // ? mark make the type nullable: allow to assign null value
        public static Semaphore getSemaph = new Semaphore(0, bufferSize);
        public static Semaphore setSemaph = new Semaphore(bufferSize, bufferSize);
        private object lockObj = new object(); // Lock object for synchronization

        public MultiCellBuffer() //constructor 
        {
            // add your implementation here
            multiCells = new Order[bufferSize];
        }

        public void SetOneCell(Order data)
        {
            // add your implementation here
            setSemaph.WaitOne(); // Wait if buffer is full
            lock (lockObj)
            {
                for (int i = 0; i < bufferSize; i++)
                {
                    if (multiCells[i] == null)
                    {
                        multiCells[i] = data;
                        usedCells++;
                        Console.WriteLine($"Order placed in buffer cell {i}");
                        break;
                    }
                }
            }
            getSemaph.Release();
        }

        public Order GetOneCell()
        {
            // add your implementation here
            getSemaph.WaitOne(); // Wait if buffer is empty
            Order order = null;
            lock (lockObj)
            {
                for (int i = 0; i < bufferSize; i++)
                {
                    if (multiCells[i] != null)
                    {
                        order = multiCells[i];
                        multiCells[i] = null;
                        usedCells--;
                        Console.WriteLine($"Order retrieved from buffer cell {i}");
                        break;
                    }
                }
            }
            setSemaph.Release(); // Signal data is ready
            return order;
        }
    }

    public class Order
    {
        //identity of sender of order
        private string senderId;
        //credit card number
        private long cardNo;
        //unit price of room from hotel
        private double unitPrice;
        //quantity of rooms to order
        private int quantity;

        //parametrized constructor
        public Order(string senderId, long cardNo, double unitPrice, int quantity)
        {
            //add your implementation here
            this.senderId = senderId;
            this.cardNo = cardNo;
            this.unitPrice = unitPrice;
            this.quantity = quantity;
        }

        //getter methods
        public string getSenderId()
        {
            //add your implementation here
            return senderId;
        }

        public long getCardNo()
        {
            //add your implementation here
            return cardNo;
        }
        public double getUnitPrice()
        {
            //add your implementation here
            return unitPrice;

        }
        public int getQuantity()
        {
            //add your implementation here
            return quantity;
        }

    }

    public class OrderProcessing
    {
        public static event OrderProcessEvent OrderProcess;
        //method to check for valid credit card number input
        public static bool creditCardCheck(long creditCardNumber)
        {
            // add your implementation here
            return creditCardNumber >= 5000 && creditCardNumber <= 7000;
        }

        //method to calculate the final charge after adding taxes, location charges, etc
        public static double calculateCharge(double unitPrice, int quantity)
        {
            // add your implementation here
            Random random = new Random();
            double tax = random.Next(8, 12) / 100.0;
            double locationCharge = random.Next(20, 80);
            return (unitPrice * quantity) + (unitPrice * quantity * tax) + locationCharge;
        }

        //method to process the order
        public static void ProcessOrder(Order order)
        {
            // add your implementation here
            if (creditCardCheck(order.getCardNo()))
            {
                double totalAmount = calculateCharge(order.getUnitPrice(), order.getQuantity());
                Console.WriteLine($"Order confirmed for Travel Agent {order.getSenderId()} - Total Amount: ${totalAmount}");
                OrderProcess?.Invoke(order, totalAmount);
            }
            else
            {
                Console.WriteLine("Invalid Credit Card. Order Rejected.");
            }
        }
    }

    public class TravelAgent
    {
        public static event OrderCreationEvent orderCreation;
        private static Random rnd = new Random();

        public void agentFun()
        {
            // add your implementation here
            while (MainClass.hotelThreadRunning)
            {
                Thread.Sleep(rnd.Next(500, 1000)); // Sleep for random time between 500ms and 1000ms
                createOrder(Thread.CurrentThread.Name); // Create order for the agent
            }
            Console.WriteLine($"Travel agent {Thread.CurrentThread.Name} is stopping...");
        }
        public void orderProcessConfirm(Order order, double orderAmount)
        {
            // add your implementation here
            Console.WriteLine($"Travel Agent {order.getSenderId()}'s order is confirmed. Charged: ${orderAmount}");
        }

        private void createOrder(string senderId)
        {
            // add your implementation here
            long cardNo = rnd.Next(5000, 7000);
            int quantity = rnd.Next(1, 5);
            double unitPrice = Hotel.currentRoomPrice;
            Order order = new Order(senderId, cardNo, unitPrice, quantity);
            Console.WriteLine($"Travel Agent {senderId} created an order for {quantity} rooms at ${unitPrice} each.");
            MainClass.buffer.SetOneCell(order);
            orderCreation?.Invoke();
        }
        public void agentOrder(double roomPrice, Thread travelAgent) // Callback from hotel thread
        {
            // add your implementation here
            Console.WriteLine($"Incoming order for room with price {roomPrice}");
            createOrder(travelAgent.Name);
        }
    }

    public class Hotel
    {
        public static double currentRoomPrice = 100; //random current agent price
        static int threadNo = 0;
        static int eventCount = 0;
        public static event PriceCutEvent PriceCut;

        public void hotelFun()
        {
            // add your implementation here
            while (eventCount < 10)
            {
                double newPrice = pricingModel();
                if (newPrice < currentRoomPrice)
                {
                    Console.WriteLine("Updating the price and calling price cut event");
                    updatePrice(newPrice);
                    Console.WriteLine($"New price is {newPrice}");
                }
                else
                {
                    currentRoomPrice = newPrice;
                }
                if (MultiCellBuffer.getSemaph.WaitOne(0))
                {
                    MultiCellBuffer.getSemaph.Release();
                    takeOrder();
                }
                Thread.Sleep(500);
            }
            MainClass.hotelThreadRunning = false;
        }

        //using random method to generate random room prices
        public double pricingModel()
        {
            Random rnd = new Random();
            double price = rnd.Next(80, 160);
            return price;
        }

        public void updatePrice(double newPrice)
        {
            // add your implementation here
            currentRoomPrice = newPrice;
            eventCount++;
            if (PriceCut != null)
            {
                if (MainClass.travelAgentThreads != null)
                {
                    foreach (Thread agentThread in MainClass.travelAgentThreads)
                    {
                        if (agentThread != null)
                        {
                            PriceCut(newPrice, agentThread);
                        }
                    }
                }
            }
        }

        public void takeOrder() // callback from travel agent
        {
            // add your implementation here
            Order order = MainClass.buffer.GetOneCell();
            if (order != null)
            {
                threadNo++;
                Thread orderThread = new Thread(() => OrderProcessing.ProcessOrder(order));
                orderThread.Name = "Order_" + threadNo;
                orderThread.Start();
            }

        }
    }
}